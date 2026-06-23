export const meta = {
  name: 'scaffold-service',
  description: 'Scaffold a new Threadly microservice mirroring catalog-service + CLAUDE.md, then build/test it with an auto-fix loop.',
  whenToUse: 'When adding a service (basket, ordering, inventory) that must follow the locked-in Clean Architecture pattern. Pass a spec via args.',
  phases: [
    { title: 'Scaffold', detail: 'create projects, references, packages, and all layer code' },
    { title: 'Verify', detail: 'dotnet build + test' },
    { title: 'Fix', detail: 'repair on failure, then re-verify (up to 2x)' },
  ],
}

// args (the service spec), e.g.:
//   { name: 'basket', store: 'Redis',
//     summary: 'per-user cart; calls Catalog.Sdk for price',
//     details: 'Entity Basket (userId + items). Use StackExchange.Redis, NOT EF Core. Publish Basket.Sdk. No OrderPlaced.' }
const spec = args ?? {}
if (!spec.name) {
  log('⚠ No args.name — pass a spec like { name: "basket", store: "Redis", summary: "...", details: "..." }. Aborting.')
  return { error: 'missing args.name' }
}
const Pascal = spec.name.charAt(0).toUpperCase() + spec.name.slice(1)

const SCAFFOLD_SCHEMA = {
  type: 'object',
  required: ['createdProjects', 'notes'],
  properties: {
    createdProjects: { type: 'array', items: { type: 'string' } },
    notes: { type: 'string' },
  },
}
const VERIFY_SCHEMA = {
  type: 'object',
  required: ['ok'],
  properties: {
    ok: { type: 'boolean' },
    summary: { type: 'string' },
    errors: { type: 'string' },
  },
}

const conventions = `AUTHORITATIVE: Read CLAUDE.md in full (repo root) and obey it — it is binding. Use apps/catalog-service as the EXACT structural template; mirror its project layout, naming, inward-only references, DI extensions, thin MVC controllers, use cases named <Verb><Noun>UseCase with ExecuteAsync, FluentValidation validators invoked inside the use case, repository interfaces in *.Application.Contracts implemented in *.Infrastructure, EF Core code-first (entities in Domain, configs in Infrastructure), OTel via the Threadly.Shared.Telemetry package, string lengths via Threadly.Shared.Kernel's StringLengths, and the *.Sdk typed-client pattern. Threadly.Shared.* are consumed as NuGet packages from ./nuget-local — do NOT add the Shared projects to the solution. Target net10.0; the solution is Threadly.slnx.`

phase('Scaffold')
const scaffold = await agent(
  `Scaffold a new microservice in the Threadly monorepo (repo root is the current working directory).

${conventions}

SERVICE TO CREATE — ${Pascal} (folder apps/${spec.name}-service/):
  store:   ${spec.store ?? 'Postgres'}
  summary: ${spec.summary ?? '(none given)'}
  details: ${spec.details ?? '(none given)'}

Create projects mirroring catalog's shape: src/${Pascal}.Domain, ${Pascal}.Application.Contracts, ${Pascal}.Application, ${Pascal}.Infrastructure, ${Pascal}.Api, ${Pascal}.Sdk; tests/${Pascal}.UnitTests. Add each to Threadly.slnx and wire references inward-only exactly as catalog does. Add the same packages catalog uses where they apply (for a Redis store use StackExchange.Redis instead of EF Core/Npgsql; for a Kafka publisher/consumer use the Threadly.Shared.Messaging package once it exists). Implement a small but real domain with at least one query + one command use case (the command guarded by a FluentValidation validator), a repository interface + implementation, a thin controller, the ${Pascal}.Sdk typed client + wire contracts + Add${Pascal}Client extension, and a couple of unit tests against a fake repository. Controllers must contain NO business logic. Use the dotnet CLI and file tools only — do NOT run any database, Docker, or cluster commands. Return the created project paths and notes.`,
  { label: `scaffold:${spec.name}`, phase: 'Scaffold', agentType: 'general-purpose', schema: SCAFFOLD_SCHEMA },
)

phase('Verify')
let verify = await agent(
  `Verify ${spec.name}-service. Run \`dotnet build Threadly.slnx -c Debug\`, then \`dotnet test Threadly.slnx\`. Report ok=true ONLY if both succeed. On failure, put the key compiler/test errors verbatim into 'errors'. Do not change any code in this step.`,
  { label: `verify:${spec.name}`, phase: 'Verify', agentType: 'general-purpose', schema: VERIFY_SCHEMA },
)

let attempts = 0
while (verify && !verify.ok && attempts < 2) {
  attempts++
  phase('Fix')
  await agent(
    `The build/test for ${spec.name}-service failed. Fix it while obeying CLAUDE.md and mirroring catalog-service. Do not weaken the architecture to make it pass. Errors:\n${verify.errors ?? verify.summary ?? ''}`,
    { label: `fix:${spec.name}#${attempts}`, phase: 'Fix', agentType: 'general-purpose' },
  )
  verify = await agent(
    `Re-run \`dotnet build Threadly.slnx -c Debug\` and \`dotnet test Threadly.slnx\`. Report ok and any remaining errors verbatim.`,
    { label: `reverify:${spec.name}#${attempts}`, phase: 'Verify', agentType: 'general-purpose', schema: VERIFY_SCHEMA },
  )
}

return { service: spec.name, createdProjects: scaffold?.createdProjects ?? [], verified: verify?.ok ?? false, verify }
