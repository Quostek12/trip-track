using Workers.Api.Models;

namespace Workers.Api.DTOs;

public record WorkerScheduleDTOResponse(Guid Id, Guid WorkerId, DateTime Date, DateTime StartTime, DateTime EndTime, ScheduleType Type, AbsenceType? AbsenceType);

public record WorkerScheduleDTORequest(
    Guid WorkerId,
    DateTime StartTime,
    DateTime EndTime,
    ScheduleType Type,
    AbsenceType? AbsenceType);