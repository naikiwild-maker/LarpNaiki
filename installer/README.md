# Сборка установщика

Помести актуальный комплект в payload. Скопируй StartLarpNaiki.cs, AutoUpdate.cs и build-start.py в payload/source и запусти python payload/source/build-start.py. Сценарий setup.nsi использует список файлов удаления remove-files.nsh, который должен соответствовать содержимому payload.

Для стабильной версии используй тег vX.Y.Z и файл LarpNaiki-Setup-X.Y.Z.exe. Обновление проверяет SHA-256 по данным GitHub. Четвёртая цифра AssemblyVersion обозначает внутренний номер сборки. Версия pre.5 видит только предварительные теги. Для неё v0.1.1-pre.6 содержит копию установщика 0.1.1 с идентичным SHA-256.
