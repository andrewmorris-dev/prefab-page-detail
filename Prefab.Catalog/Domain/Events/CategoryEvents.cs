using Prefab.Domain.Common;

namespace Prefab.Catalog.Domain.Events;

public sealed record CategoryCreated(Guid CategoryId, string Name) : Event;

public sealed record CategoryRenamed(Guid CategoryId, string OldName, string NewName) : Event;
