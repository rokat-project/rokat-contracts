# ![Rokat Contracts](.github/readme/cover.svg)

[🇬🇧 English](README.md) · **🇷🇺 Русский**

Rokat Contracts описывает обмен данными между клиентом, сервером, ботами и каталогом сообществ. Устанавливать контракты отдельно не нужно.

[Скачать клиент для Windows](https://github.com/rokat-project/rokat-client/releases/latest) · [Установить сервер](https://github.com/rokat-project/rokat-server/blob/master/README.ru.md#установка)

## Справочник API

| API | Документация |
| --- | --- |
| HTTP API приложения | [OpenAPI](schemas/app/openapi.yaml) |
| AppHub · `/hubs/v1/app` | [Методы](schemas/app/signalr-methods.md), [события](schemas/app/signalr-events.md), [структуры данных](schemas/app/signalr-schemas.json) |
| HTTP и SignalR для ботов | [Установка, разрешения, команды и события](schemas/bot/bots.yaml) |
| Обновления | [Подписанный манифест стабильного выпуска, указатель сайта и примеры](schemas/updates/README.md) |

## Подключение и идентичность

[Транспорт Rokat v1](schemas/transport/README.md) работает поверх Noise для HTTP и TLS с проверкой сертификата для HTTPS. До передачи HTTP-запросов проверяется идентичность сервера. При первом подключении по Noise возможна подмена, поэтому запомненный ключ сервера проверяется при последующих соединениях.

Для подключения через интернет используйте [публичный адрес сервера](https://github.com/rokat-project/rokat-server/blob/master/deploy/prod/network.md).
