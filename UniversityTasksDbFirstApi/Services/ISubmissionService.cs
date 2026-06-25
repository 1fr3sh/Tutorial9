using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Services;

public interface ISubmissionService
{
    Task<ServiceResult<SubmissionDto>> CreateAsync(CreateSubmissionDto dto);
    Task<ServiceResult<SubmissionDto>> GradeAsync(int submissionId, GradeSubmissionDto dto);
    Task<ServiceResult<bool>> DeleteAsync(int submissionId);
}
