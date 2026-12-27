# Structural checks use Ruby's standard library. No network or credentials.
require 'yaml'
def require_contract(condition, message)
  abort message unless condition
end

paths = Dir['.github/workflows/*.yml'].select do |path|
  File.read(path).match?(/environment: (registry|production)$/)
end
require_contract(paths == ['.github/workflows/cd.yml'], 'Expected one CD workflow with both environments')
workflow = YAML.safe_load(File.read(paths.first))
triggers = workflow['on'] || workflow.fetch(true)
ci = YAML.safe_load(File.read('.github/workflows/ci.yml'))
require_contract(triggers == {'workflow_run' => {'workflows'=>[ci.fetch('name')], 'types'=>['completed'], 'branches'=>['main']}}, 'Start CD only from completed main CI')
require_contract(workflow.fetch('permissions') == {}, 'No shared token privileges')
require_contract(workflow.dig('concurrency','cancel-in-progress') == false, 'Never cancel a deployment in progress')
jobs = workflow.fetch('jobs')
publish = jobs.fetch('publish')
deploy = jobs.fetch('deploy')
require_contract(publish['environment'] == 'registry' && deploy['environment'] == 'production', 'Keep environments separate')
require_contract(publish.dig('permissions','packages') == 'write', 'Publisher needs package write')
require_contract(deploy['permissions'].values.all? { |v| v == 'read' }, 'Deploy token must be read only')
guard = publish.fetch('if')
["github.ref == 'refs/heads/main'", "workflow_run.conclusion == 'success'", "workflow_run.head_repository.full_name == github.repository", "workflow_run.head_sha == github.sha", "workflow_run.event == 'push'", "workflow_run.event == 'workflow_dispatch'", "workflow_run.path == '.github/workflows/ci.yml'"].each do |clause|
  require_contract(guard.include?(clause), "Missing CI condition #{clause}")
end
require_contract(!workflow.to_s.include?('inputs.') && !workflow.to_s.include?('secrets.'), 'No manual inputs or SSH secrets on GitHub runners')
scripts = publish.fetch('steps').map { |step| step['run'] }.compact
require_contract(scripts.any? { |s| s.include?('git rev-parse HEAD') && s.include?('wait-main') }, 'Check actual checkout and wait for independent checks')
require_contract(scripts.any? { |s| s.include?('check-release.sh main') && s.include?('bash deploy/publish.sh') }, 'Check current main before push')
require_contract(scripts.none? { |s| s.match?(/\bdocker\s+(?:login|logout)\b/) }, 'Do not persist registry credentials through Docker login')
publication = publish.fetch('steps').find { |step| step['run'].to_s.include?('bash deploy/publish.sh') }
require_contract(publication.dig('env', 'GH_TOKEN') == '${{ github.token }}', 'Publish with the current job token')
require_contract(deploy['needs'] == 'publish' && !deploy.key?('if'), 'Every successful publication must begin deployment')
require_contract(deploy.to_s.include?('needs.publish.outputs.artifact') && deploy.to_s.include?('check-release.sh manifest'), 'Verify the artifact from this run')
require_contract(deploy.to_s.include?('check-release.sh main') && deploy.to_s.include?('wait-hetzner.sh'), 'Require current main and live deployment confirmation')
require_contract(File.read('deploy/Caddyfile').include?('default_sni {$DV_HOST}'), 'Bare IP clients omit SNI')
