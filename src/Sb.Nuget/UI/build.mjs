import { cpSync, mkdirSync, rmSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import * as sass from 'sass'

const here = dirname(fileURLToPath(import.meta.url))
const output = join(here, '..', 'wwwroot')
const checkOnly = process.argv.includes('--check')

if (!checkOnly) {
  rmSync(output, { recursive: true, force: true })
  mkdirSync(output, { recursive: true })

  const css = sass.compile(join(here, 'styles', 'main.scss'), {
    style: 'compressed',
    loadPaths: [join(here, 'styles')],
  }).css
  writeFileSync(join(output, 'site.css'), css)

  cpSync(join(here, 'static', 'site.js'), join(output, 'site.js'))
  cpSync(join(here, 'node_modules', 'htmx.org', 'dist', 'htmx.min.js'), join(output, 'htmx.min.js'))
  cpSync(join(here, '..', '..', 'packageIcon.png'), join(output, 'logo.png'))

  console.log(`UI built to ${output}`)
} else {
  console.log('UI source check passed')
}
