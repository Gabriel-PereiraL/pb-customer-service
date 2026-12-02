# Contratos e topologia

JSON UTF-8, nomes camelCase, versão 1. Os identificadores são UUIDs. Exemplos usam somente identificadores artificiais.

`ClienteCadastrado`, publicado por Cadastro e consumido por Proposta:

```json
{"eventId":"10000000-0000-0000-0000-000000000001","version":1,"clienteId":"10000000-0000-0000-0000-000000000001","occurredAt":"2026-12-02T12:00:00Z"}
```

`PropostaGerada`, publicado por Proposta e consumido por Cartão:

```json
{"eventId":"20000000-0000-0000-0000-000000000001","version":1,"propostaId":"20000000-0000-0000-0000-000000000001","clienteId":"10000000-0000-0000-0000-000000000001","score":860,"status":"Aprovado","occurredAt":"2026-12-02T12:00:00Z"}
```

A identidade de `ClienteCadastrado` é a do cliente. A identidade de `PropostaGerada` é a da proposta. Repetições mantêm identidade e dados persistidos. `occurredAt` não é usado para ordenação ou deduplicação.

| Exchange direct durável | Routing key | Fila durável |
|---|---|---|
| `pb.events` | `ClienteCadastrado` | `pb.proposals` |
| `pb.events` | `PropostaGerada` | `pb.cards` |
| `pb.deadletters` | `pb.proposals` | `pb.proposals.dlq` |
| `pb.deadletters` | `pb.cards` | `pb.cards.dlq` |

Cada fila de entrada tem `x-dead-letter-exchange=pb.deadletters` e routing key correspondente ao seu nome. Toda aplicação declara a mesma topologia idempotentemente; isso permite publicar antes de os consumidores iniciarem.

Mensagens publicadas pela aplicação têm `delivery_mode=2`, `content_type=application/json`, `type` com o nome do evento e `message_id` com sua identidade. A publicação usa `mandatory` e confirmação rastreada no cliente RabbitMQ.

Somente versão 1 é aceita. Todos os campos dos exemplos são obrigatórios: omissão gera erro de desserialização, inclusive score e occurredAt. Score zero explicitamente informado permanece válido. Campos adicionais são tolerados pelo serializador. Mudança incompatível exige nova versão e adaptação explícita. Não há autenticação de conteúdo: a origem confiável é uma hipótese do ambiente local.
