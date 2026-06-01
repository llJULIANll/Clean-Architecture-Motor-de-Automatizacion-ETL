-- 1. EXECUTE + RECOVERY (COMBINADO)

-- Execute OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-001', 'Execute', 'Running', GETUTCDATE());

-- Recovery OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-002', 'Recovery', 'Running', GETUTCDATE());

-- DUPLICADO (DEBE FALLAR si índice activo)
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-001', 'Execute', 'Running', GETUTCDATE());


-- 2. SOLO EXECUTE

-- OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-010', 'Execute', 'Running', GETUTCDATE());

-- OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-011', 'Execute', 'Running', GETUTCDATE());

-- DUPLICADO (DEBE FALLAR)
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-010', 'Execute', 'Running', GETUTCDATE());


-- 3. SOLO RECOVERY

-- OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-020', 'Recovery', 'Running', GETUTCDATE());

-- OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-021', 'Recovery', 'Running', GETUTCDATE());

-- DUPLICADO (DEBE FALLAR)
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-020', 'Recovery', 'Running', GETUTCDATE());


-- 4. SOLO CLEANUP

-- OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-030', 'Cleanup', 'Running', GETUTCDATE());

-- OK
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-031', 'Cleanup', 'Running', GETUTCDATE());

-- DUPLICADO (DEBE FALLAR por índice Cleanup)
INSERT INTO Audit.ProcessExecutions
(Id, [Key], [Type], [Status], StartedAt)
VALUES
(NEWID(), 'FILE-030', 'Cleanup', 'Running', GETUTCDATE());