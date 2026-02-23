using Prefab.Catalog.Domain.Entities;
using Prefab.Domain.Common;

namespace Prefab.Catalog.Domain.Events;

public sealed record AttributeDefinitionCreated(Guid AttributeDefinitionId, string Name, AttributeDataType DataType) : Event;
