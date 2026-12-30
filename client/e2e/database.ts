import { spawnSync } from 'node:child_process'
import { DATABASE, SQL_SERVER } from './settings.ts'

/** Deletes the database of the browser tests. Returns false when sqlcmd is missing or the server refuses. */
export function dropDatabase() {
  const server = /Server=([^;]+)/i.exec(SQL_SERVER)?.[1] ?? 'localhost'
  const query = `IF DB_ID('${DATABASE}') IS NOT NULL BEGIN ALTER DATABASE [${DATABASE}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${DATABASE}] END`
  return spawnSync('sqlcmd', ['-S', server, '-E', '-C', '-b', '-Q', query]).status === 0
}
