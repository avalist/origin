import * as migration_20261230_093222_initial from './20261230_093222_initial';

export const migrations = [
  {
    up: migration_20261230_093222_initial.up,
    down: migration_20261230_093222_initial.down,
    name: '20261230_093222_initial'
  },
];
