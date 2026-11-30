(() => {
  function activateTab(group, target) {
    document.querySelectorAll(`[data-tab-group="${group}"]`).forEach((button) => {
      button.classList.toggle('is-active', button.dataset.tabTarget === target);
    });
    document.querySelectorAll(`[data-tab-panel="${group}"]`).forEach((panel) => {
      panel.classList.toggle('is-hidden', panel.dataset.panelId !== target);
    });
  }

  document.addEventListener('click', (event) => {
    const tab = event.target.closest('[data-tab-group]');
    if (tab) {
      activateTab(tab.dataset.tabGroup, tab.dataset.tabTarget);
      return;
    }

    const copyButton = event.target.closest('[data-copy-text], [data-copy-target]');
    if (copyButton) {
      let text = copyButton.dataset.copyText ?? '';
      if (!text && copyButton.dataset.copyTarget) {
        text = document.querySelector(copyButton.dataset.copyTarget)?.textContent ?? '';
      }
      if (text) {
        copyText(text).then((ok) => {
          if (!ok) return;
          copyButton.classList.add('is-copied');
          const oldLabel = copyButton.getAttribute('aria-label');
          copyButton.setAttribute('aria-label', 'Copied');
          window.setTimeout(() => {
            copyButton.classList.remove('is-copied');
            if (oldLabel) copyButton.setAttribute('aria-label', oldLabel);
          }, 1600);
        });
      }
    }
  });

  document.addEventListener('change', (event) => {
    const checkbox = event.target.closest('[data-select-all]');
    if (!checkbox) return;
    const table = document.querySelector(`[data-select-table="${checkbox.dataset.selectAll}"]`);
    table?.querySelectorAll('input[name="selected"]').forEach((item) => {
      item.checked = checkbox.checked;
    });
  });

  async function copyText(text) {
    try {
      if (navigator.clipboard && window.isSecureContext) {
        await navigator.clipboard.writeText(text);
        return true;
      }
    } catch {
      // Fall back to the legacy selection-based approach.
    }

    const textarea = document.createElement('textarea');
    textarea.value = text;
    textarea.setAttribute('readonly', '');
    textarea.style.position = 'fixed';
    textarea.style.top = '-1000px';
    textarea.style.opacity = '0';
    document.body.appendChild(textarea);
    try {
      textarea.select();
      return document.execCommand('copy');
    } catch {
      return false;
    } finally {
      textarea.remove();
    }
  }

  function escapeXml(value) {
    return value
      .replaceAll('&', '&amp;')
      .replaceAll('<', '&lt;')
      .replaceAll('>', '&gt;')
      .replaceAll('"', '&quot;')
      .replaceAll("'", '&apos;');
  }

  function configureSourcePage() {
    const nameEl = document.getElementById('source-name');
    const urlEl = document.getElementById('source-url');
    const usernameEl = document.getElementById('configure-username');
    const passwordEl = document.getElementById('configure-password');
    const apiKeyEl = document.getElementById('configure-api-key');

    if (!nameEl || !urlEl || !usernameEl || !passwordEl || !apiKeyEl) {
      return;
    }

    const name = nameEl.textContent.trim();
    const url = urlEl.textContent.trim();

    const update = () => {
      const username = usernameEl.value.trim() || '<username>';
      const password = passwordEl.value || '<password>';
      const hasCredentials = Boolean(usernameEl.value.trim() || passwordEl.value);
      const apiKey = apiKeyEl.value.trim() || '<your-api-key>';

      const dotnetAddBase = `dotnet nuget add source "${url}" --name "${name}"`;
      const dotnetAdd = hasCredentials
        ? `${dotnetAddBase} --username "${username}" --password "${password}" --store-password-in-clear-text`
        : dotnetAddBase;
      const nugetAdd = hasCredentials
        ? `nuget sources add -Name "${name}" -Source "${url}" -UserName "${username}" -Password "${password}"`
        : `nuget sources add -Name "${name}" -Source "${url}"`;

      const xml = [
        '<?xml version="1.0" encoding="utf-8"?>',
        '<configuration>',
        '  <packageSources>',
        `    <add key="${escapeXml(name)}" value="${escapeXml(url)}" />`,
        '  </packageSources>',
      ];
      if (hasCredentials) {
        xml.push(
          '  <packageSourceCredentials>',
          `    <${name}>`,
          `      <add key="Username" value="${escapeXml(username)}" />`,
          `      <add key="ClearTextPassword" value="${escapeXml(password)}" />`,
          `    </${name}>`,
          '  </packageSourceCredentials>',
        );
      }
      xml.push('</configuration>');

      setText('dotnet-add-source', dotnetAdd);
      setText('nuget-add-source', nugetAdd);
      setText('nuget-config', xml.join('\n'));
      setText('dotnet-push', `dotnet nuget push <package.nupkg> --source "${name}" --api-key "${apiKey}" --allow-insecure-connections`);
      setText('nuget-push', `nuget push package.nupkg -Source "${name}" -ApiKey "${apiKey}"`);
      setText('save-api-windows', `[Environment]::SetEnvironmentVariable("NUGET_API_KEY", "${apiKey}", "User")`);
      setText('push-without-key', `dotnet nuget push <package.nupkg> --source "${name}" --allow-insecure-connections`);
      setText('save-api-linux', `echo 'export NUGET_API_KEY="${apiKey}"' >> ~/.bashrc`);
      setText('save-api-nuget', `nuget setApiKey "${apiKey}" -Source "${url}"`);
    };

    function setText(id, value) {
      const element = document.getElementById(id);
      if (element) element.textContent = value;
    }

    [usernameEl, passwordEl, apiKeyEl].forEach((input) => {
      input.addEventListener('input', update);
    });
    update();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', configureSourcePage);
  } else {
    configureSourcePage();
  }
})();
