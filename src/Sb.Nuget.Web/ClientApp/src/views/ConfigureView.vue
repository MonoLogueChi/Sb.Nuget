<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import CopyButton from '../components/CopyButton.vue'
import { apiUrl } from '../api/client'
import { loadSettings, settings } from '../settings'

const username = ref('')
const password = ref('')
const apiKey = ref('')

const sourceName = computed(
  () => settings.sourceName || settings.title || 'Sb.Nuget',
)
const sourceUrl = computed(
  () => `${window.location.origin}${apiUrl('/v3/index.json')}`,
)
const hasRestoreCredentials = computed(
  () => Boolean(username.value.trim() || password.value),
)
const restoreUsername = computed(
  () => username.value.trim() || '<username>',
)
const restorePassword = computed(
  () => password.value || '<password>',
)
const pushApiKey = computed(
  () => apiKey.value.trim() || '<your-api-key>',
)

const dotnetAddSource = computed(() => {
  const base = `dotnet nuget add source "${sourceUrl.value}" --name "${sourceName.value}"`

  return hasRestoreCredentials.value
    ? `${base} --username "${restoreUsername.value}" --password "${restorePassword.value}" --store-password-in-clear-text`
    : base
})

const nugetAddSource = computed(() => {
  const base = `nuget sources add -Name "${sourceName.value}" -Source "${sourceUrl.value}"`
  return hasRestoreCredentials.value
    ? `${base} -UserName "${restoreUsername.value}" -Password "${restorePassword.value}"`
    : base
})

const nugetConfig = computed(() => {
  const lines = [
    '<?xml version="1.0" encoding="utf-8"?>',
    '<configuration>',
    '  <packageSources>',
    `    <add key="${escapeXml(sourceName.value)}" value="${escapeXml(sourceUrl.value)}" />`,
    '  </packageSources>',
  ]

  if (hasRestoreCredentials.value) {
    lines.push(
      '  <packageSourceCredentials>',
      `    <${sourceName.value}>`,
      `      <add key="Username" value="${escapeXml(restoreUsername.value)}" />`,
      `      <add key="ClearTextPassword" value="${escapeXml(restorePassword.value)}" />`,
      `    </${sourceName.value}>`,
      '  </packageSourceCredentials>',
    )
  }

  lines.push('</configuration>')
  return lines.join('\n')
})

const dotnetPush = computed(
  () =>
    `dotnet nuget push <package.nupkg> --source "${sourceName.value}" --api-key "${pushApiKey.value}" --allow-insecure-connections`,
)

const nugetPush = computed(
  () =>
    `nuget push package.nupkg -Source "${sourceName.value}" -ApiKey "${pushApiKey.value}"`,
)

const saveApiKeyWindows = computed(
  () => `[Environment]::SetEnvironmentVariable("NUGET_API_KEY", "${pushApiKey.value}", "User")`,
)

const saveApiKeyLinux = computed(
  () => `echo 'export NUGET_API_KEY="${pushApiKey.value}"' >> ~/.bashrc`,
)

const pushWithoutApiKey = computed(
  () => `dotnet nuget push <package.nupkg> --source "${sourceName.value}" --allow-insecure-connections`,
)

const saveApiKeyNuget = computed(
  () => `nuget setApiKey "${pushApiKey.value}" -Source "${sourceUrl.value}"`,
)

function escapeXml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&apos;')
}

onMounted(() => {
  void loadSettings()
})
</script>

<template>
  <section class="page configure-page">
    <div class="page-header">
      <h1>Configure source</h1>
      <p class="page-subtitle">
        Restore packages from this private source, or publish packages to it.
      </p>
    </div>

    <div class="alert alert-warning configure-security-note" role="note">
      <p>
        <strong>Local-only credentials:</strong> Username, password and API key are used
        only in this browser to build the commands and <code>NuGet.config</code> below.
        They are never sent to this server.
      </p>
    </div>

    <div class="configure-grid">
      <section class="card content-card">
        <h2>Source</h2>
        <dl class="source-details">
          <div class="source-row">
            <dt>Name</dt>
            <dd>
              <code class="source-value">{{ sourceName }}</code>
              <CopyButton :text="sourceName" label="Copy source name" />
            </dd>
          </div>
          <div class="source-row">
            <dt>URL</dt>
            <dd>
              <code class="source-value">{{ sourceUrl }}</code>
              <CopyButton :text="sourceUrl" label="Copy source URL" />
            </dd>
          </div>
        </dl>
        <p class="configure-note">
          Default name: <code>Ui:SourceName</code>.
        </p>
      </section>

      <section class="card content-card">
        <h2>Restore from this source</h2>
        <p class="configure-note">
          For a private source, configure the same username and password on the server in
          <code>Authentication:Credentials</code>. These credentials are only used for
          restore; they are not the push API key.
        </p>

        <div class="credential-grid">
          <label class="field">
            <span>Username</span>
            <input
              v-model="username"
              type="text"
              autocomplete="username"
              spellcheck="false"
              placeholder="publisher"
            />
          </label>
          <label class="field">
            <span>Password</span>
            <input
              v-model="password"
              type="password"
              autocomplete="current-password"
              placeholder="password"
            />
          </label>
        </div>

        <h3>.NET CLI</h3>
        <div class="configure-command">
          <code>{{ dotnetAddSource }}</code>
          <CopyButton :text="dotnetAddSource" label="Copy .NET CLI source command" />
        </div>

        <h3>NuGet CLI</h3>
        <div class="configure-command">
          <code>{{ nugetAddSource }}</code>
          <CopyButton :text="nugetAddSource" label="Copy NuGet CLI source command" />
        </div>

        <h3>NuGet.config</h3>
        <p class="configure-note">
          Add this to a repository-level <code>NuGet.config</code>, or merge the sections
          into your user-level NuGet config. XML credentials require the source name to be
          a valid XML element name; use a name without spaces, such as
          <code>Sb.Nuget</code>.
        </p>
        <div class="configure-command configure-command-stack">
          <pre><code>{{ nugetConfig }}</code></pre>
          <CopyButton :text="nugetConfig" label="Copy NuGet.config" />
        </div>
        <p class="configure-note">
          <code>ClearTextPassword</code> stores the password as plain text. On Windows you
          can instead use <code>dotnet nuget add source</code> without
          <code>--store-password-in-clear-text</code> to store an encrypted password.
        </p>
      </section>

      <section class="card content-card">
        <h2>Publish a package</h2>
        <p class="configure-note">
          Push uses an API key configured on the server in
          <code>Authentication:ApiKeys</code>. API keys are not used for restore.
        </p>

        <label class="field">
          <span>API key</span>
          <input
            v-model="apiKey"
            type="password"
            autocomplete="off"
            spellcheck="false"
            placeholder="paste your API key"
          />
        </label>

        <h3>dotnet CLI</h3>
        <div class="configure-command">
          <code>{{ dotnetPush }}</code>
          <CopyButton :text="dotnetPush" label="Copy dotnet push command" />
        </div>

        <h3>NuGet CLI</h3>
        <div class="configure-command">
          <code>{{ nugetPush }}</code>
          <CopyButton :text="nugetPush" label="Copy NuGet push command" />
        </div>

        <h3>Permanently save the API key</h3>
        <p class="configure-note">
          <code>dotnet nuget push</code> reads <code>NUGET_API_KEY</code> when
          <code>--api-key</code> is omitted. Set it once per user and reopen the terminal.
        </p>

        <h3>Windows</h3>
        <div class="configure-command">
          <code>{{ saveApiKeyWindows }}</code>
          <CopyButton :text="saveApiKeyWindows" label="Copy Windows API key setup" />
        </div>
        <p class="configure-note">
          After setting the environment variable, push without <code>--api-key</code>:
        </p>
        <div class="configure-command">
          <code>{{ pushWithoutApiKey }}</code>
          <CopyButton :text="pushWithoutApiKey" label="Copy push command using NUGET_API_KEY" />
        </div>

        <h3>Linux / macOS</h3>
        <div class="configure-command">
          <code>{{ saveApiKeyLinux }}</code>
          <CopyButton :text="saveApiKeyLinux" label="Copy Linux API key setup" />
        </div>
        <p class="configure-note">
          Reload the shell with <code>source ~/.bashrc</code>, then use the same
          <code>dotnet nuget push</code> command without <code>--api-key</code>.
        </p>

        <h3>nuget.exe</h3>
        <p class="configure-note">
          The classic <code>nuget.exe</code> can store an API key for a source:
        </p>
        <div class="configure-command">
          <code>{{ saveApiKeyNuget }}</code>
          <CopyButton :text="saveApiKeyNuget" label="Copy nuget.exe setApiKey command" />
        </div>
        <p class="configure-note">
          API key persistence is separate from private-source restore credentials.
          For restore, use <code>Authentication:Credentials</code> and
          <code>packageSourceCredentials</code> as shown above.
        </p>
      </section>
    </div>
  </section>
</template>
