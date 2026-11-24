# Core backend decisions and open items

The configured fyp_Humrah database is reachable and permits catalog inspection. The initial timeout is resolved. Whole-ride allocation and the segment fare policy are confirmed. No schema approval is currently needed for driver publish.

RideSeat has no unique index on RideShareId and SeatNumber. Acceptance serializes allocations on the parent ride. The dedicated SQL Server test proved the last-seat race under this lock discipline. If other writers cannot participate in the same lock discipline, propose a unique index after a duplicate audit and seek approval before applying it.
