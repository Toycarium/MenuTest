fx_version 'cerulean'
game 'gta5'

author 'Toycarium'
description 'vMenu2 - Lightweight Vehicle Menu'
version '1.0.0'

-- Файлы, доступные для чтения (наш парсер JSON)
files {
    'Newtonsoft.Json.dll',
    'config/vehicles.json'
}

-- Клиентская часть UI и логики
client_scripts {
    'MenuAPI.dll',
    'vMenu2.Client.net.dll'
}

-- Серверная часть (пока пустая, но dll уже будет собираться)
server_scripts {
    'vMenu2.Server.net.dll'
}