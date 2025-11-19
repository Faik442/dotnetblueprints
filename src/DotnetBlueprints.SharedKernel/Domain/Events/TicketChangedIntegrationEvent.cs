using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotnetBlueprints.SharedKernel.Domain.Events;

public sealed record TicketChangedIntegrationEvent(
    Guid EventId,
    Guid TicketId,
    string EventType,
    string Status,
    string Priority,
    Guid? AssigneeId,
    Guid UpdatedBy,
    DateTimeOffset UpdatedAt,
    object? Payload
);
