UPDATE
    JobExecutionLog
SET
    FinishedAt = /*@ finishedAt */'',
    Status = /*@ status */'',
    Message = /*@ message */'',
    ErrorDetail = /*@ errorDetail */''
WHERE
    Id = /*@ id */0
