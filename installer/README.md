# Сборка установщика

Помести актуальный комплект в payload. Скопируй StartLarpNaiki.cs, AutoUpdate.cs и build-start.py в payload/source и запусти python payload/source/build-start.py. Сценарий setup.nsi использует список файлов удаления remove-files.nsh, который должен соответствовать содержимому payload.

Номер сборки в AssemblyVersion и DisplayVersion соответствует тегу GitHub. Например, версия 0.1.1.5 использует тег v0.1.1-pre.5 и файл LarpNaiki-Setup-0.1.1-pre.5.exe. У файла в GitHub Releases должна быть контрольная сумма SHA-256, которую GitHub рассчитывает при загрузке.
