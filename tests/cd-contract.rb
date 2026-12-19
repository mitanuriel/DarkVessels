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
require_contract(triggers.keys == ['workflow_dispatch'], 'CD must be manual')
inputs = triggers.fetch('workflow_dispatch').fetch('inputs')
require_contract(inputs.keys.sort == %w[deploy receipt], 'Delivery must not ask for a commit SHA')
require_contract(inputs.values.none? { |input| input['required'] }, 'No required manual inputs')
require_contract(inputs.fetch('deploy').fetch('default') == false, 'Deployment must be opt-in')
require_contract(inputs.fetch('receipt').fetch('default') == '', 'No receipt for delivery')
require_contract(workflow.fetch('permissions') == {}, 'No shared token privileges')
jobs = workflow.fetch('jobs')
publish = jobs.fetch('publish')
deploy = jobs.fetch('deploy')
require_contract(publish['environment'] == 'registry' && deploy['environment'] == 'production', 'Keep environments separate')
require_contract(publish.dig('permissions','packages') == 'write', 'Publisher needs package write')
require_contract(deploy['permissions'].values.all? { |v| v == 'read' }, 'Deploy token must be read only')
require_contract(publish['if'] == "github.ref == 'refs/heads/main'", 'Dispatch only on main')
require_contract(!workflow.to_s.include?('inputs.revision'), 'Use the dispatched commit')
scripts = publish.fetch('steps').map { |step| step['run'] }.compact
require_contract(scripts.any? { |script| script.include?('check-release.sh inputs "$GITHUB_SHA" "$(git rev-parse HEAD)"') }, 'Check the actual checkout')
require_contract(scripts.count { |script| script.include?('check-release.sh main') } == 2, 'Check current main before build and push')
require_contract(deploy.to_s.include?('check-release.sh main'), 'Recheck main before deployment')
require_contract(!publish.to_s.include?('secrets.'), 'Publisher cannot use SSH credentials')
require_contract(deploy['needs'] == 'publish' && deploy['if'].include?('inputs.deploy') && deploy['if'].include?("needs.publish.result == 'success'"), 'Block deployment if publication failed or was skipped')
require_contract(deploy.to_s.include?('needs.publish.outputs.artifact') && deploy.to_s.include?('check-release.sh manifest'), 'Verify the artifact from this run')
require_contract(deploy.to_s.include?('StrictHostKeyChecking=yes') && deploy.to_s.include?('DEPLOY_ENABLED'), 'Require a pinned and enabled target')
require_contract(File.read('deploy/Caddyfile').include?('default_sni {$DV_HOST}'), 'Bare IP clients omit SNI')
