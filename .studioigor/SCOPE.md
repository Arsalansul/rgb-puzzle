# Scope — the contract in numbers

## Reference inventory
- Прототип проверяет одну основную механику на одном холсте; сравнение с полноценными редакторами не является целью.

## Contract
- [ ] Brush gym scene: 1 pcs — count: git ls-files Assets/Game/Scenes/BrushGym.unity | find /c /v ""
- [ ] Canvas model: 1 1000x1000 RGB canvas — count: git grep -l "1000" -- Assets/Game/Code/Runtime/Canvas | find /c /v ""
- [ ] Input families: 2 pcs (mouse, touch) — count: git grep -l "Pointer" -- Assets/Game/Code/Runtime/Input | find /c /v ""
- [ ] Runtime assembly: 1 asmdef — count: git ls-files Assets/Game/Game.asmdef | find /c /v ""

## Deferred until brush approval
- Save/load, PNG export, progression, menus, multiplayer, server, hosting and monetization.
