# ModFolder

ゲームに入れるModフォルダの中身。

- `StageModInfo.xml` : Mod情報。IDは `AlltheBookLib`(コードの `packageId` と同じにする)
- `Data/PassiveList.xml` : このModで追加するパッシブ
- `Assemblies/` : ビルドした `AlltheBookLib.dll` をここに入れる(dllは.gitignoreでコミットされない)

使う時はこのフォルダごと `LibraryOfRuina_Data/Mods/AlltheBookLib` にコピーする。
