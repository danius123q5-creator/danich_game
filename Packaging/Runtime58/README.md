# Engineer Defense 5.8.1.1.1

Эта папка содержит исходники игровых сборок, входящих в Windows-релиз 5.8.1.1.1, и проверки сетевого протокола.

1. Распакуйте содержимое папки `Engineer Defense 5.8.1.1.1` из ZIP версии 5.8.1.1.1 в каталог `Game` рядом с каталогом `Source`.
2. В Windows с Visual Studio Build Tools и MSBuild выполните `.\Source\Build.ps1`. Скрипт собирает три игровые DLL, проверяет сетевой протокол и копирует DLL в `Game\Zombie Engineer_Data\Managed`.
3. Запустите `Game\Zombie Engineer.exe`. Для проверки передачи мира двум локальным процессам используйте `.\Source\Checks\Check-DefensePeers.ps1 -SavePath <файл.gdf> -ExitStyle graceful`. Значение `abrupt` проверяет аварийное завершение хоста. Проверка работает на копиях сохранения.
