# Cadastro de clientes

API REST de cadastro e consulta. Publica `ClienteCadastrado` para iniciar o fluxo de crédito.

Tecnologias: ASP.NET Core/.NET 10, EF Core, SQLite e RabbitMQ.Client. Testes com xUnit; execução local com Docker Compose.

## Execução completa

Pré-requisito: Docker com containers Linux e Docker Compose v2. Para testes fora do Docker, SDK .NET 10.

Clone os três repositórios como diretórios irmãos:

```sh
git clone https://github.com/Gabriel-PereiraL/pb-customer-service.git
git clone https://github.com/Gabriel-PereiraL/pb-credit-proposal-service.git
git clone https://github.com/Gabriel-PereiraL/pb-credit-card-service.git
cd pb-customer-service
docker compose up -d --build
```

O Compose fica somente no serviço de clientes. Portas locais: clientes 5081, propostas 5082, cartões 5083 e RabbitMQ Management 15672. Os bancos e o broker usam volumes independentes.

O broker usa `pb_local` / `pb_local`, credenciais descartáveis de demonstração. `.env.example` permite substituir essas credenciais antes da primeira inicialização. Alterar as variáveis depois não altera usuários já persistidos no volume do broker.

```sh
docker compose ps
docker compose logs -f proposal card
docker compose down
```

`down` preserva os dados. `docker compose down -v` apaga os volumes e todos os dados da demonstração.

## Endpoints

| Método | Caminho | Comportamento |
|---|---|---|
| POST | `/api/v1/clientes` | 201 no cadastro novo; 200 na repetição equivalente; 400 para dados inválidos; 409 para CPF com dados divergentes; 503 se publicação não for confirmada |
| GET | `/api/v1/clientes/{id}` | 200 com cadastro ou 404 |

Exemplo no PowerShell, com dados de demonstração:

```powershell
$body = @{ nome = 'Cliente de teste'; cpf = '52998224725'; email = 'cliente@example.test' } | ConvertTo-Json
$cliente = Invoke-RestMethod http://localhost:5081/api/v1/clientes -Method Post -ContentType application/json -Body $body
Invoke-RestMethod "http://localhost:5081/api/v1/clientes/$($cliente.id)"
Invoke-RestMethod "http://localhost:5082/api/v1/propostas/$($cliente.id)"
Invoke-RestMethod "http://localhost:5083/api/v1/cartoes/$($cliente.id)"
```

Proposta e cartões são assíncronos: pode ser necessário repetir as consultas. A ausência de proposta retorna 404; cartões ainda não emitidos ou proposta negada retornam lista vazia.

## Testes e execução individual

Na raiz deste repositório:

```sh
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/CustomerService --urls http://localhost:5081
```

Os testes de validação são unitários; a unicidade de CPF é verificada com SQLite real em memória. A suíte de testes não requer RabbitMQ.

A execução individual requer RabbitMQ acessível. Para iniciar somente o broker: `docker compose up -d rabbitmq`.

| Variável | Padrão fora do Docker | Finalidade |
|---|---|---|
| `Database__Path` | `data/customers.db` | Arquivo SQLite, relativo ao diretório de execução |
| `RabbitMq__Host` | `localhost` | Host do broker |
| `RabbitMq__Port` | `5672` | Porta AMQP |
| `RabbitMq__Username` | `pb_local` | Usuário local |
| `RabbitMq__Password` | `pb_local` | Senha local |
| `ASPNETCORE_URLS` | Definido pela execução | Endereço HTTP |

## Decisões e hipóteses

- Nome, CPF e e-mail são obrigatórios. CPF usa dígitos verificadores; não há consulta cadastral externa. E-mail tem validação sintática e domínio com ponto; não há confirmação de existência.
- Um cliente por CPF normalizado. Repetição equivalente reutiliza o cliente e republica o evento; nome divergente ou e-mail diferente, desconsiderando maiúsculas, gera conflito.
- O evento contém apenas identificação: CPF e e-mail não são enviados aos demais serviços.
- O serviço declara a topologia antes de publicar, usa mensagem persistente, `mandatory` e publisher confirms.
- Após o commit, a publicação independe do cancelamento HTTP e usa o token de parada da aplicação e o timeout de dez segundos do publicador. O envio continua sendo aguardado.
- A integração abre conexão por publicação, aceitando esse custo no baixo volume local.
- O schema é criado com `EnsureCreated`, sem migrations nesta demonstração.

## Limitações

Não há Transactional Outbox. Uma queda entre persistência e publicação pode deixar cadastro sem evento. Uma falha de publicação retorna 503, embora o cadastro já exista; repetir o mesmo POST tenta publicar novamente. Sem repetição não há reparação automática. Confirmação do broker não significa conclusão de proposta ou cartão.

Não há autenticação, alta disponibilidade, emissor real ou garantia de processamento exatamente uma vez. Portas do Compose são restritas a localhost. A execução demonstra comportamento local, não uma implantação de produção.

## Fluxo e verificação

![Fluxo de concessão de crédito](docs/fluxograma.png)

- [Fluxograma](docs/fluxograma.svg)
- [Fonte editável do fluxograma — SVG](docs/fluxograma.svg)
- [Contratos e topologia](docs/contratos.md)
- [Roteiro de verificação manual](docs/verificacao-manual.md)
