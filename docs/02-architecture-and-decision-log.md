# Architecture and decisions

```mermaid
flowchart LR
    Flutter --> API[ASP.NET JWT controller]
    API --> Service[Routing service]
    Service --> OSRM
    API -. later milestones .-> SQL[SQL Server]
```

Route preview is a read-only operation. Preserve existing Flutter and account APIs. Preview route IDs identify geometry within a response. Proposed for publish: revalidate the selected route before persisting its geometry and ordered stops. Live schema, status vocabulary, seat policy and pricing are unresolved. Sequence: preview, publish, search, bookings, lifecycle, pricing, HTTP tracking, two-account verification. Groups, messaging, notifications, safety enhancements, SignalR and payments are deferred.

## Confirmed core policies

- Use only the configured fyp_Humrah SQL Server. Catalog inspection is read-only.
- A seat assigned on acceptance stays exclusive to one booking on that ride, regardless of leg overlap. Pending requests reserve nothing. Use a SQL transaction and an authoritative ride lock plus uniqueness if the schema supports it. Keep segment occupancy separate from physical seat allocation.
- Split approved journey cost by road distance and occupant count, including the driver. No surge or separate pickup-detour charges. Final rider prices cannot exceed their accepted quotes. Round down each rider total to cents; the driver absorbs residual cents and any amount removed by caps.
