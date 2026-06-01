# Clean Architecture — Motor de Automatización ETL · .NET 10

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?logo=microsoft-sql-server)](https://www.microsoft.com/sql-server)
[![Quartz](https://img.shields.io/badge/Quartz-3.18-blue)](https://www.quartz-scheduler.net/)
[![Selenium](https://img.shields.io/badge/Selenium-4.44-43B02A?logo=selenium)](https://www.selenium.dev/)
[![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-1.15-F5A623?logo=opentelemetry)](https://opentelemetry.io/)

---

Organizo este README en tres partes:

1. [**La aplicación**](#parte-1-la-aplicación) — el motor de automatización, su arquitectura, ejecución, decisiones técnicas y tecnologías
2. [**El caso de prueba**](#parte-2-caso-de-prueba) — el flujo de análisis real que construí para validarlo
3. [**Resultados**](#parte-3-resultados) — dashboards en Excel y Power BI

---

# Parte 1: La aplicación

## Un vistazo rápido

| Aspecto | Qué encontrás acá |
|---------|------------------|
| **Arquitectura** | 4 capas con dependencias estrictas en una sola dirección |
| **Motor de ejecución** | Runtime propio con heartbeat, detección de zombis, limpieza y recuperación automática |
| **Patrones** | Strategy, Factory, Provider, Facade, Scope, Resolve, Unit of Work, AsyncLocal |
| **Concurrencia** | Índices únicos filtrados en SQL Server |
| **Transacciones** | TransactionProvider con contextos descartables, commit/rollback centralizado y retry |
| **Trazabilidad** | RuntimeTracker: logs, trazas OpenTelemetry y eventos persistidos por operación |
| **Idempotencia** | SHA256 del contenido — mismo archivo, mismo hash, no se reprocesa |
| **Batch processing** | Flujo perezoso con lotes de tamaño fijo sin cargar todo en memoria |
| **Calendarización** | Quartz con 3 trabajos de distinta frecuencia y misfire handling |
| **Automatización** | Selenium WebDriver: bot que navega, espera, clic y descarga |
| **Observabilidad** | Serilog + OpenTelemetry → OTLP → Grafana |
| **Base de datos** | 3 esquemas, stored procedures, migraciones automáticas, RCSI |

---

## Qué es esto

Un motor de automatización de procesos ETL que construí desde cero con .NET 10. En lugar de usar herramientas existentes, diseñé y programé un runtime propio que resuelve los problemas reales de la automatización: ejecución programada, control de concurrencia, detección de procesos colgados, limpieza de residuos, recuperación de fallos y visibilidad total.

Separa tres responsabilidades:
- **Qué ejecutar** — el servicio de aplicación con la lógica de negocio
- **Cuándo ejecutarlo** — la calendarización con Quartz
- **Cómo garantizar que sea confiable** — el motor de runtime

Para probarlo con un escenario real, lo apliqué a un flujo de análisis de datos que se documenta en la [Parte 2](#parte-2-caso-de-prueba).

---

## Lo que apliqué

### Clean Architecture

Cuatro proyectos con una regla que no se negocia: las capas internas no conocen a las externas. El dominio define las entidades sin dependencias. La aplicación declara contratos y orquesta casos de uso. La infraestructura implementa todo. El host conecta las piezas.

### Motor de ejecución

El centro del proyecto. Recibe una clave, un tipo (Ejecutar, Limpiar, Recuperar) y una acción genérica. No sabe qué hace la acción — solo gestiona su ciclo:

```
  1. Adquirir bloqueo → intenta insertar un registro en BD
     └── Si ya hay uno activo para la misma clave, falla
     └── Si hay zombis (latido expirado), los marca como fallidos

  2. Iniciar loop de latido → cada N segundos escribe la hora en BD
     └── Si falla, cancela la ejecución mediante token

  3. Ejecutar la acción genérica

  4a. Éxito → marca Completada
      └── Si es Ejecutar/Recuperar: vincula esta ejecución como
          la recuperación de las ejecuciones fallidas anteriores
      └── Si es Limpiar: vincula esta ejecución como la limpieza
          de la ejecución fallida target

  4b. Error → marca Fallida con tipo y mensaje

  5. Limpiar contexto (AsyncLocal) y cancelar tokens
```

**Ejecutar.** Corre el flujo completo. Sin precondiciones. Al completarse con éxito, se vincula como responsable de la recuperación de todas las ejecuciones fallidas anteriores de la misma clave. Esto significa que si una ejecución normal tiene éxito después de una falla, la información ya está actualizada y no hace falta ejecutar una recuperación separada.

**Limpiar.** Busca ejecuciones fallidas sin limpiar dentro de una ventana de tiempo. Por cada una, ejecuta la acción de limpieza (borrar archivos descargados, borrar datos temporales). Al completarse, se vincula como responsable de la limpieza de esa ejecución fallida. Sin ejecución fallida, no hay limpieza.

**Recuperar.** Busca ejecuciones fallidas que ya fueron limpiadas pero que ninguna ejecución posterior las haya recuperado aún, dentro de una ventana de tiempo. Si encuentra, re-ejecuta el mismo pipeline. Al completarse, se vincula como responsable de la recuperación de todas las ejecuciones fallidas anteriores.

La relación es secuencial: sin falla no hay limpieza, sin limpieza no hay recuperación. Pero si una ejecución normal tiene éxito después de una falla, deja las fallidas anteriores como recuperadas — el dato vuelve a estar fresco sin necesidad del paso de recuperación.

### TransactionProvider

En aplicaciones web es común compartir un DbContext por request. Para un worker service 24/7 eso no funciona: el ChangeTracker se acumula, las conexiones quedan abiertas y las transacciones se mezclan con la lógica de negocio.

Diseñé TransactionProvider, un componente que centraliza el ciclo de vida de la base de datos:

**Contextos descartables.** Cada operación crea su propio DbContext desde una fábrica en lugar de compartir uno. Se usa y se destruye al salir. El ChangeTracker se mantiene mínimo porque cada instancia solo conoce las entidades que necesita para esa operación.

**Transacciones explícitas.** Cuando se requiere atomicidad, inicia una transacción, ejecuta la lógica, hace commit, y si algo falla hace rollback. Todo desde el mismo lugar. Los proveedores de datos nunca llaman SaveChanges — solo definen qué hacer.

**Reintentos automáticos.** Integra la estrategia de ejecución de EF Core que reintenta ante deadlocks y timeouts de SQL Server. Esencial para procesos sin supervisión.

Esto me permite tener sesiones cortas, control total sobre commit/rollback y proveedores enfocados solo en la lógica de datos.

### RuntimeTracker

Cada paso dentro de un servicio necesita visibilidad. Diseñé RuntimeTracker, que envuelve cualquier operación y genera tres salidas:

**Logs.** Cada operación registra inicio y fin con duración mediante Serilog, con contexto de la ejecución actual.

**Trazas OpenTelemetry.** Cada operación crea un span con tags: ID de ejecución, clave del proceso, ID de destino (para limpiezas) y duración. Todos los spans de una misma ejecución se agrupan en un trace.

**Eventos persistidos.** Opcionalmente guarda eventos en la tabla de auditoría con tipo (Info, Warning, Error) y timestamp.

Se usa así: se crea un scope al inicio, cada paso relevante se envuelve con el tracker, que mide duración con Stopwatch, emite logs, crea spans y persiste eventos. Al salir del scope, todo se libera automáticamente.

### Control de concurrencia

No hay locks en memoria, no hay Redis, no hay semáforos. La base de datos es la autoridad mediante dos índices únicos filtrados:

- **Índice de procesamiento**: único en clave y tipo donde el estado sea "Corriendo" y el tipo sea Ejecutar o Recuperar. Ejecutar y Recuperar comparten el mismo candado — no pueden correr al mismo tiempo para la misma clave.
- **Índice de limpieza**: único en clave y estado donde el estado sea "Corriendo" y el tipo sea Limpiar. La limpieza puede correr en paralelo con Ejecutar o Recuperar, pero dos limpiezas de la misma clave no pueden coincidir.

Procesos de distinta clave siempre pueden ejecutarse en paralelo.

### Configuración del runtime

El motor expone parámetros configurables con valores por defecto:

| Parámetro | Default | Qué controla |
|-----------|---------|-------------|
| HeartbeatInterval | 10s | Cada cuánto el proceso activo escribe su hora en BD |
| ZombieThreshold | 30s | Si un proceso no late por este tiempo, se considera muerto |
| CleanupBatchSize | 10 | Cuántas fallas procesa por ciclo de limpieza |
| CleanupWindow | 7 días | Ventana hacia atrás para buscar fallas a limpiar |
| RecoveryWindow | 7 días | Ventana hacia atrás para buscar fallas a recuperar |

Los trabajos de ejemplo de este proyecto sobreescriben: ejecución con latido 30s y umbral zombi 10min cada 10 minutos; limpieza con latido 30s y umbral zombi 5min cada 30 segundos; recuperación con latido 30s y umbral zombi 10min cada 1 minuto.

### Procesamiento por lotes

Los archivos pueden tener millones de filas. Implementé un flujo perezoso que lee línea por línea, acumula hasta un tamaño fijo de lote, transforma, persiste con inserción masiva y libera. El consumo de memoria se mantiene constante sin importar el tamaño del archivo.

### Idempotencia

Cada archivo se hashea por su contenido. Si el hash ya existe asociado a una ejecución exitosa, se ignora. Mismo contenido = mismo hash = cero reprocesos.

### Lectura de formatos

Cada formato (XLSX, CSV) tiene su propio lector. Una fábrica resuelve el adecuado según la extensión. Nuevo formato = nuevo lector, sin tocar el código existente.

---

## Cómo usé las tecnologías

**Quartz.** Programé tres trabajos con frecuencias independientes. Cada trabajo es una clase separada con protección contra ejecución concurrente como red de seguridad secundaria (la primaria son los índices de BD). Usan misfire handling para no acumularse si el sistema estuvo ocupado. Inyectan el runtime y el servicio, configuran latido y umbral, y los conectan. La calendarización quedó desacoplada de la lógica de negocio.

**Entity Framework Core.** Diseñé tres esquemas en SQL Server: Core (datos maestros), Staging (datos en transformación, optimizado para bulk insert) y Audit (trazabilidad con índices únicos filtrados). Implementé stored procedures para deduplicación con CTE, UPSERT con MERGE y limpieza selectiva. Las migraciones se aplican con `dotnet ef database update`.

En cuanto a performance, optimicé cada operación contra los cuellos de botella típicos de EF Core. Para actualizaciones uso `ExecuteUpdateAsync` en lugar de cargar entidades completas al contexto — emite SQL directamente sin traer datos. Para inserciones masivas uso `BulkInsertAsync` con `BulkConfig` ajustado (BatchSize, PreserveInsertOrder desactivado, SetOutputIdentity desactivado) que minimiza el overhead en cada lote. Y la fábrica de contextos (`IDbContextFactory`) mantiene el ChangeTracker al mínimo porque cada operación crea su propio contexto y lo descarta al terminar — no hay acumulación de entidades trackeadas entre operaciones.

**Selenium WebDriver.** Para fuentes sin API, programé un bot que abre Chrome, navega a la URL, espera que el botón de descarga esté visible con timeout, hace scroll y clic mediante JavaScript, monitorea la carpeta hasta que el archivo esté completo y calcula el hash. La abstracción IBot permite agregar bots de distintas fuentes sin cambiar el resto.

**Serilog.** Tres destinos simultáneos: consola (tema Literate), archivo (rotación diaria) y OpenTelemetry (logs a Grafana). Cada entrada incluye contexto: servicio, versión, entorno, ID de ejecución y clave de proceso.

**OpenTelemetry.** Tres señales a Grafana por OTLP: trazas con spans por operación, métricas de HTTP Client y Runtime .NET, y logs vía Serilog. Si no se configura, la app funciona igual sin OTLP.

**ClosedXML.** Lectura de archivos .xlsx sin Excel instalado, combinado con el procesamiento por lotes.

**BulkExtensions.** Inserción masiva por lotes de 5000 registros.

**Workspace.** Cada ejecución tiene su propia carpeta temporal que se crea al iniciar y se destruye al terminar. La limpieza de ejecuciones fallidas también borra el workspace correspondiente. Un barrido general elimina carpetas huérfanas antiguas.

---

## Patrones de diseño

| Patrón | Cómo lo apliqué |
|--------|----------------|
| **Strategy** | Lectores de archivos intercambiables por extensión |
| **Factory** | Creación de sesiones de navegador Chrome |
| **Abstract Factory** | Fábrica que resuelve el lector según la extensión |
| **Provider** | Cada entidad con su proveedor de datos sobre TransactionProvider |
| **Facade** | Cargador, runtime y servicios como fachadas de subsistemas complejos |
| **Unit of Work** | TransactionProvider centraliza commit, rollback y retry |
| **Scope** | RuntimeTracker envuelve cada operación con tracking |
| **Resolve** | Fábrica que resuelve el Strategy correcto para una extensión |
| **Chain of Responsibility** | Bootstrapper → inicializadores → seeds |
| **RAII (Dispose)** | Workspaces, scopes y sesiones de navegador con limpieza automática |
| **AsyncLocal** | Contexto de ejecución propagado sin pasarlo por parámetro |

---

## Cómo levantar el proyecto

### Requisitos

- .NET 10 SDK
- SQL Server 2022
- Google Chrome
- (Opcional) Cuenta de Grafana para OTLP

### Pasos

1. **Ejecutar el script de inicialización** (`Docs/Scripts/DB/Q22052026_INIT.sql`) contra tu instancia de SQL Server. Este script crea la base de datos, habilita `READ_COMMITTED_SNAPSHOT` (RCSI) —que evita que las lecturas bloqueen escrituras y vicecersa—, crea el login y usuario de base de datos, y asigna los permisos necesarios.

2. **Configurar la conexión** en `appsettings.json` dentro de `ETL/ETL.Host/`:

```json
{
  "ConnectionStrings": {
    "Default": "Data Source=localhost;Database=BI;Encrypt=False;TrustServerCertificate=False;Application Name=ETL;Command Timeout=60"
  },
  "Observability": {
    "ServiceName": "ETL",
    "ServiceVersion": "1.0.0",
    "OtlpEnabled": false,
    "GrafanaOtlp": {
      "AuthHeader": "Basic <base64>",
      "LogEndpoint": "https://otlp-gateway.grafana.net/otlp/v1/logs",
      "TraceEndpoint": "https://otlp-gateway.grafana.net/otlp/v1/traces",
      "MetricEndpoint": "https://otlp-gateway.grafana.net/otlp/v1/metrics"
    }
  }
}
```

3. **Aplicar las migraciones** para crear los esquemas, tablas, índices y stored procedures:

```bash
dotnet ef database update --project ETL/ETL.Infrastructure --startup-project ETL/ETL.Host
```

4. **Ejecutar la aplicación:**

```bash
dotnet run --project ETL/ETL.Host
```

El **AppBootstrapper** carga automáticamente los datos iniciales (semillas como países, tipos de catálogo, etc.) necesarios para el funcionamiento. No requiere intervención manual.

5. **(Opcional) Observabilidad.** Si configuraste los endpoints de Grafana, la aplicación envía trazas, métricas y logs por OTLP. Si no, funciona igual — Serilog escribe a consola y archivo local.

---

## Stack y versiones

| Tecnología | Versión |
|-----------|---------|
| .NET | 10 |
| Entity Framework Core | 10.0 |
| SQL Server | 2022 |
| Quartz | 3.18 |
| Selenium WebDriver | 4.44 |
| ClosedXML | 0.105 |
| Serilog | 4.3 |
| OpenTelemetry | 1.15 |

---

# Parte 2: Caso de prueba

### 1. Entendimiento del Problema

#### Objetivo General

Desarrollar una solución automatizada que permita obtener, procesar y visualizar información relacionada con los casos y defunciones del virus del COVID-19 para conocer su impacto en México y otras partes del mundo.

#### ¿Para qué se necesita?

- Reducir el trabajo manual de descarga y procesamiento de información.
- Centralizar datos provenientes de distintas fuentes.
- Facilitar el análisis histórico y comparativo del impacto del COVID-19.
- Permitir la visualización de tendencias mediante gráficos e indicadores.
- Obtener información útil para toma de decisiones y análisis estadístico.

### 2. Definición de Requerimientos

#### 2.1 Proceso de Automatización

##### 2.1.1 Objetivo del proceso

Se requiere una aplicación automatizada capaz de:

- Descargar archivos de datos relacionados con COVID-19 desde fuentes externas.
- Validar y procesar por lotes la información descargada.
- Almacenar los datos de manera estructurada.
- Asegurar que no se procese un mismo archivo más de una vez.

##### 2.1.2 Frecuencia de Ejecución

La aplicación deberá recuperar la información una vez al día a las 11:59 PM los siete días de la semana para cualquier fuente de información.

##### 2.1.3 Almacenamiento

Los datos obtenidos del proceso automatizado deberán almacenarse en una base de datos SQL Server para su posterior análisis.

##### 2.1.4 Requerimientos no funcionales

El proceso automatizado deberá:

- Ser tolerante a errores.
- Permitir escalabilidad futura.
- Registrar logs de ejecución.
- Soportar reintentos controlados.
- Evitar duplicidad de información.
- Permitir mantenimiento sencillo.

#### 2.2 Análisis Requerido

##### 2.2.1 Objetivo del análisis

El reporte resultante deberá presentar información relacionada con el impacto del COVID-19 mediante indicadores, métricas y visualizaciones derivadas de los datos procesados.

##### 2.2.2 Indicadores

###### 2.2.2.1 Análisis Descriptivo

- Total de casos confirmados.
- Total de defunciones registradas.
- Primer día de contagio.
- Último día de contagio.
- Total de días en pandemia.
- Total de semanas en pandemia.
- Total de casos por cada 100 mil habitantes.
- Total de muertes por cada 100 mil habitantes.

###### 2.2.2.2 Análisis Geográfico

- Top 5 países con mayor número de contagios.
- Top 5 países con mayor número de contagio por cada 100 mil habitantes.
- Densidad de contagios por país.

###### 2.2.2.3 Análisis Temporal

- Tendencia de crecimiento de contagios por semana por cada país.
- Tendencia de crecimiento de defunciones por semana por cada país.

##### 2.2.3 Consideraciones Analíticas

Los países sujetos a análisis son:

- Alemania
- Brasil
- Canadá
- China
- Corea del Sur
- España
- Estados Unidos
- Francia
- Italia
- Japón
- México

El análisis temporal considerará como inicio de pandemia para cada país el primer día con casos registrados. Los indicadores relacionados con semana y día de pandemia serán calculados de forma relativa por país. Los análisis poblacionales utilizarán la cantidad de habitantes de cada país como base de normalización por cada 100 mil habitantes.

##### 2.2.4 Requerimiento no funcional

El reporte deberá actualizar automáticamente la información a partir de los datos procesados y almacenados en la base de datos.

### 3. Identificación de las Fuentes de Información

#### 3.1 European Center for Disease Prevention and Control

##### 3.1.1 Definición

La información será obtenida desde el portal oficial del European Centre for Disease Prevention and Control, el cual publica datasets relacionados con casos y defunciones de COVID-19 a nivel mundial.

##### 3.1.2 Tipo de Fuente

- Fuente externa.
- Fuente pública.
- Dataset estructurado.
- Archivo tipo XLSX.
- Archivo de tipo acumulado.

##### 3.1.3 Naturaleza de la fuente

La fuente de datos corresponde a un archivo en formato XLSX de tipo acumulado, el cual contiene el histórico completo de casos y defunciones por país, actualizándose diariamente mediante la incorporación de nuevos registros sin eliminar los existentes. En consecuencia, el proceso de obtención de datos debe realizarse mediante una extracción completa en cada ejecución. El proceso deberá filtrar únicamente los países sujetos a análisis, realizar limpieza y estandarización de datos por lotes para su futuro almacenamiento.

##### 3.1.4 Medio de Obtención

La información será descargada automáticamente mediante una URL pública proporcionada por ECDC en su sitio oficial.

### 4. Identificación de Datos

#### 4.1 Definición

Dados los indicadores que se plantean obtener, es necesario los siguientes datos:

- Fecha de contagio.
- Lugar de contagio.
- Cantidad de contagios.
- Cantidad de defunciones.
- Día de pandemia.
- Semana de pandemia.
- Población del país.
- Número de casos por cada 100 mil habitantes.
- Número de defunciones por cada 100 mil habitantes.

#### 4.1.2 Matríz de Suficiencia

Worksheet MTS del libro [`Docs/Documentos de análisis.xlsx`](Docs/Documentos%20de%20an%C3%A1lisis.xlsx).

#### 4.1.3 Determinación de equivalencias

Debido a que el proyecto que se plantea únicamente cuenta con una fuente de datos, no es necesario determinar campos equivalentes para relacionar registros entre distintas fuentes.

### 5. Modelado de Datos

#### 5.1 Diccionario de datos

Disponible en [`Docs/Documentos de análisis.xlsx`](Docs/Documentos%20de%20an%C3%A1lisis.xlsx).

#### 5.2 Diagrama Entidad-Relación

![Diagrama ER](Docs/Diagrama%20ER.png)

---

# Parte 3: Resultados

Los artefactos de análisis (diccionario de datos, matriz de suficiencia y dashboard, y otros documentos generados dentro del proyecto como scripts de base de datos, imagenes, gráficos, etc.) están en [`Docs/`](Docs/).

## Dashboard Excel

| Imagen | Descripción |
|--------|-------------|
| ![Dashboard sin filtros](Docs/Screenshots/Dashboard%20Excel%20sin%20filtros.png) | Visión general del dashboard con datos de todos los países |
| ![Dashboard México](Docs/Screenshots/Dashboard%20Excel%20M%C3%A9xico.png) | Dashboard filtrado para México |
| ![Catálogo de países](Docs/Screenshots/Cat%C3%A1log%20de%20pa%C3%ADses%20en%20Excel%20a%20partir%20de%20Code%20en%20BD.png) | Códigos de países de base de datos y su traducción para visualización en tablas y dashboard |
| ![Datos desde SQL](Docs/Screenshots/Data%20en%20excel%20dada%20una%20conexi%C3%B3n%20SQL%20y%20campos%20adicionales%20de%20an%C3%A1lisis.png) | Datos importados desde SQL Server con campos adicionales de análisis |
| ![Tablas pivote](Docs/Screenshots/Tablas%20y%20Tablas%20pivote%20para%20construcci%C3%B3n%20de%20dashboard.png) | Tablas y tablas pivote utilizadas para la construcción del dashboard |

## Dashboard Power BI

| Imagen | Descripción |
|--------|-------------|
| ![Dashboard en Power BI](Docs/Screenshots/Dashboard%20en%20Power%20BI.png) | Dashboard en Power BI con indicadores descriptivos, geográficos y tendencias temporales |

## Observabilidad (Grafana + OpenTelemetry)

| Imagen | Descripción |
|--------|-------------|
| ![Logs en Grafana](Docs/Screenshots/Logs%20en%20grafana.png) | Logs de la aplicación visualizados en Grafana |
| ![Métricas de aplicación](Docs/Screenshots/Metricas%20de%20aplicaci%C3%B3n%20en%20grafana.png) | Métricas de rendimiento y estado de la aplicación |
| ![Trazas en Grafana](Docs/Screenshots/Trazas%20en%20grafana.png) | Trazas completas de ejecución en Grafana |
| ![Traza correcta](Docs/Screenshots/Visualizaci%C3%B3n%20de%20traza%20correcta.png) | Visualización de una traza completada exitosamente |
| ![Traza con error](Docs/Screenshots/Visualizaci%C3%B3n%20de%20traza%20con%20error.png) | Visualización de una traza con error en la ejecución |

---

## Lo que aprendí (y lo que sigue)

**Consistencia sin infraestructura externa.** La base de datos bien diseñada reemplaza Redis, locks en memoria y orquestadores. Un índice único filtrado coordina concurrencia, tolera caídas y maneja fallos de red. Es la lección más práctica que me llevo: resolver a nivel de datos lo que otros resuelven con más servicios.

**DbContext no es singleton.** En un worker service 24/7, compartir el contexto satura conexiones y acumula ChangeTracker. Aislar cada operación con su propio contexto —usar y descartar— fue un cambio de paradigma. Aplica a cualquier proceso background.

**Visibilidad sin fricción.** Envolver cada operación con un tracker que genera logs, trazas y eventos automáticos me dio trazabilidad sin ensuciar el código. Hoy debuggeo siguiendo trazas en Grafana, no revisando archivos de log.

**Los archivos grandes se procesan en lotes pequeños.** Millones de filas entran en memoria de a 5000 por vez. El runtime se mantiene estable, el consumo es constante y el pipeline nunca se bloquea.

**El hash del contenido es la única verdad.** Idempotencia sin estado externo, sin banderas, sin tablas de control. Si el hash ya existe, no se reprocesa. Punto.

**Automatizar un navegador es más arte que ciencia.** Esperas explícitas, clics por JavaScript, monitoreo de descargas. La web real no respeta timeouts bonitos. Aislar el bot detrás de una interfaz permitió cambiar de fuente sin tocar el resto.

**Las tres señales de OpenTelemetry valen más juntas.** Traza, métrica y log del mismo momento en una sola pantalla acelera cualquier diagnóstico. Implementarlo fue configurar endpoints — el valor está en la correlación.

**El análisis de requerimientos no es un trámite, es el plano.** Definir indicadores, validar cobertura con una matriz de suficiencia y modelar los datos antes de codificar evitó retrabajo y dio dirección a todo el desarrollo.

**Excel + SQL Server es BI sin herramientas de BI.** Consultas directas, tablas pivote, medidas calculadas y un clic para actualizar. Suficiente para análisis exploratorio y dashboards funcionales.

**El ciclo completo vale más que cada parte.** Análisis → automatización → visualización. Cada capa resuelve un problema distinto, pero ninguna funciona sin las otras. Integrarlas fue lo más satisfactorio del proyecto.

Este proyecto no está terminado — es el primero de varios que tengo en mente. Cada concepto que apliqué me dejó una lista de cosas nuevas que aprender, y eso es lo mejor que me llevo.
