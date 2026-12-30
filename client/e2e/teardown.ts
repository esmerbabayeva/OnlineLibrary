import { dropDatabase } from './database.ts'

export default function teardown() {
  if (!dropDatabase()) console.warn('The test database was not deleted.')
}
