# pokedex-lite
A readonly Pokedex for https://pokeapi.co/ data.

The API uses HybridCache with a five-minute absolute expiration. HybridCache does
not support the previous sliding expiration. Without a configured distributed
cache, entries are local to each API instance.
