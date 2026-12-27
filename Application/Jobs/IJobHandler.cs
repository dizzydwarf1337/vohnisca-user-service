using Domain.Models.Schedule;
using Domain.Models.Schedule.Enums;

namespace Application.Jobs;

// One kind of job. It only changes the data and says its words to the Herald: the runner saves all of it together with the
// job's own mark, so a job is done once or not at all.
public interface IJobHandler
{
    JobKind Kind { get; }
    Task Run(Job job, DateTime now, CancellationToken ct);
}
