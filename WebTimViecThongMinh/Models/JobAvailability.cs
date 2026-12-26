namespace WebTimViecThongMinh.Models;

// A deadline is inclusive through the last day in the local server time zone.
public readonly record struct JobAvailability(int Id, DateTime? Deadline, bool Active)
{
    public bool Expired => Deadline.HasValue && Deadline.Value.Date < DateTime.Today;
    public bool CanApply => Active && !Expired;
}
