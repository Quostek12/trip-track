namespace Workers.Api.DTOs;

public record WorkerSkillDTOResponse(Guid Id, Guid WorkerId, string SkillName, DateTime ValidUntil);

public record WorkerSkillDTORequest(Guid WorkerId, string SkillName, string LicenseNumber, DateTime ValidUntil);