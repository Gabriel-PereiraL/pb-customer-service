# Verificação manual

Execute o Compose e acompanhe `docker compose logs -f proposal card`. Management: http://localhost:15672, com credenciais locais configuradas.

## Cadastro e consultas

Use o exemplo do README. Confira 201 no primeiro POST, 200 na repetição equivalente, 409 com o mesmo CPF e nome alterado, e 400 para CPF ou e-mail inválidos. Consulte o cliente, a proposta e os cartões. Como o score é simulado a partir de um UUID gerado, o exemplo não fixa uma faixa.

## As três faixas

Para verificar a integração com score determinístico, publique eventos `ClienteCadastrado` artificiais na aba Exchanges / `pb.events`, routing key `ClienteCadastrado`, delivery mode 2 e content type `application/json`.

Os identificadores de teste e resultados esperados constam abaixo, preenchidos a partir da fórmula documentada:

| clienteId | Score | Resultado |
|---|---:|---|
| `00000000-0000-0000-0000-000000000006` | 42 | Negado, sem cartão |
| `00000000-0000-0000-0000-000000000003` | 170 | Um cartão de R$ 1.000 |
| `00000000-0000-0000-0000-000000000001` | 661 | Dois cartões de R$ 5.000 |

Use `eventId=clienteId`, `version=1` e um `occurredAt` ISO-8601. Esses eventos testam Proposta e Cartão sem criar cadastro; o caminho REST completo é verificado separadamente pelo exemplo do README.

## Duplicidades

Repita o POST equivalente ou publique o mesmo evento várias vezes. A proposta deve manter o mesmo ID e a lista de cartões deve manter os mesmos IDs. Repetir uma proposta aprovada com o mesmo `propostaId` também não deve gerar novos cartões.

## Broker indisponível e reinício

Pare somente RabbitMQ: `docker compose stop rabbitmq`. Envie um novo cadastro: a publicação deve falhar com 503 após o timeout, mas o registro pode estar salvo. Inicie o broker com `docker compose start rabbitmq` e repita o mesmo POST. Aguarde as consultas. Reinicie os três serviços com `docker compose restart customer proposal card` e confira que os IDs persistiram.

## Retry e DLQ

Um JSON inválido enviado à routing key de cada consumidor deve ir para sua DLQ sem retentativa. Para verificar esgotamento, provoque indisponibilidade de escrita no banco em ambiente descartável; observe as três mensagens de retry e a DLQ após quatro tentativas. Não altere bancos que contenham dados importantes.

A verificação executada na preparação da entrega usa bloqueio de escrita no SQLite por um processo auxiliar, sem alterar endpoints nem inserir mecanismos de falha no produto. A contenção prolongada esgota as tentativas; liberar o bloqueio permite replay.

Exemplo reproduzível em um terminal, usando somente um container auxiliar de verificação:

```sh
docker run --rm --mount type=volume,source=pb-case_proposal-data,target=/data python:3.13-alpine python -u -c "import sqlite3,time; c=sqlite3.connect('/data/proposals.db'); c.execute('BEGIN IMMEDIATE'); print('LOCKED',flush=True); time.sleep(60); c.rollback()"
```

Enquanto aparecer `LOCKED`, publique em outro terminal ou pelo Management um `ClienteCadastrado` com identificador novo. Observe retry e DLQ. Para Cartão, use o volume `pb-case_card-data`, arquivo `/data/cards.db` e publique `PropostaGerada` aprovada com proposta nova. O prefixo `pb-case` é o nome padrão do Compose; se alterado, ajuste o nome do volume. A imagem Python é auxiliar desse teste e não faz parte da solução em execução.

## Replay controlado

Pare o consumidor afetado. Na DLQ, use Get messages com requeue para inspecionar e copie o payload. Corrija a causa e publique o payload no exchange `pb.events`, com a routing key original, preservando as identidades. Reinicie o consumidor e confira o efeito antes de remover a cópia da DLQ. Esse procedimento pode gerar duplicidades de entrega, protegidas pelas chaves de negócio.

Não use purge como replay. Não há ferramenta automática de replay, contagem persistente de tentativas ou garantia de transferência de DLQ sob qualquer falha de broker.
