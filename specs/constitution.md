# How DarkVessels uses specifications

The [validated product specification](product/specs.md) defines scope and behaviour. The UI, acceptance, fixture and HTTP specifications detail that behaviour. The [plan](../docs/requirements/plan.md) records technical choices and the [backlog](../docs/requirements/tasks.md) sets the sequence. Resolve scope ambiguities with the owner before implementation.

Follow the approved [test-first delivery routine](../docs/requirements/delivery-routine.md) and [agent guide](../AGENTS.md). For behaviour changes, update the specification and acceptance criteria first. Link a failing test to the requirement, implement the smallest change and verify the result independently against the criteria, including when AI drafts the test or code.

Keep default tests offline and deterministic. Record results, skips and limits in the [logbook](../docs/thesis/logbook.md). Live checks require separate authorisation. Fixture results cannot establish live-provider behaviour.
