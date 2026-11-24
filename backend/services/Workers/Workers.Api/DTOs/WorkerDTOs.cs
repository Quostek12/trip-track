using Workers.Api.Models;

namespace Workers.Api.DTOs;

public record WorkerDTOResponse(Guid Id, string FirstName, string LastName, string Email, string JobTitle, string PhoneNumber, DateTime HiredAt, ICollection<WorkerScheduleDTOResponse> WorkerSchedules, ICollection<WorkerSkillDTOResponse> WorkerSkills);
    
public record WorkerDTORequest(string FirstName, string LastName, string Email, string JobTitle, string PhoneNumber );

    