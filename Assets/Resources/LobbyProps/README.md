# Your own props for the lobby

Put models in here (`.fbx`, `.obj`, `.blend` or prefabs, with their textures and materials) and they're in the lobby editor under **YOURS**: press Play, then **F2** in the living room.

- The file's name is what it's called in there, and how a saved lobby finds it: rename it and the lobby has lost it.
- 1 unit is 1 metre, y is up, and the front looks at +z. Whatever comes out larger than 6 m or smaller than 3 cm is made 1 m large. You can change its size in the editor.
- Something flat that stands upright (a poster, a sign: less than 8 cm deep) goes on walls. Everything else stands on the floor, or on a table.
- Colour, texture, bumps, smoothness and glow are taken from its material. Scripts, lights and colliders on a prefab do nothing here.
- Everything in here ends up in the build, used or not.
