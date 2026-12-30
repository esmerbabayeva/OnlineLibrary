import { spawn, spawnSync } from 'node:child_process'
import { mkdirSync, rmSync } from 'node:fs'
import { join, resolve } from 'node:path'
import { dropDatabase } from './database.ts'
import { ADMIN_EMAIL, API_URL, DATABASE, PASSWORD, SITE_URL, SQL_SERVER } from './settings.ts'

const data = join(import.meta.dirname, '.data')
const program = join(data, 'api')
// The API keeps its files and emails in the folder it is started from.
const home = join(data, 'home')
const project = resolve(import.meta.dirname, '../../src/Liber.Api')

rmSync(home, { recursive: true, force: true })
mkdirSync(home, { recursive: true })
if (!dropDatabase()) console.warn('The old test database was not deleted, sqlcmd did not run.')

const build = spawnSync('dotnet', ['publish', project, '-c', 'Release', '-o', program, '--nologo', '-v', 'q'], { stdio: 'inherit' })
if (build.status !== 0) process.exit(build.status ?? 1)

const limits = ['AuthPerMinute', 'UploadsPerMinute', 'ReviewsPerMinute', 'ReportsPerMinute', 'RequestsPerMinute', 'PasswordChangesPerQuarterHour']
const api = spawn('dotnet', [join(program, 'Liber.Api.dll')], {
  cwd: home,
  stdio: 'inherit',
  env: {
    ...process.env,
    ASPNETCORE_ENVIRONMENT: 'Development',
    ASPNETCORE_URLS: API_URL,
    ConnectionStrings__Default: `${SQL_SERVER};Database=${DATABASE}`,
    Jwt__Key: 'only-for-the-temporary-test-database'.padEnd(48, '-'),
    Seed__AdminEmail: ADMIN_EMAIL,
    Seed__AdminPassword: PASSWORD,
    Seed__SampleData: 'true',
    Smtp__Host: '',
    Client__BaseUrl: SITE_URL,
    Serilog__MinimumLevel__Default: 'Warning',
    ...Object.fromEntries(limits.map((name) => [`RateLimits__${name}`, '100000'])),
  },
})
api.on('exit', (code) => process.exit(code ?? 1))
