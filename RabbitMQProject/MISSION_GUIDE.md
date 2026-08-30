# 🚀 Guia Prático da Missão: RabbitMQ em C# .NET 10 + MySQL

Bem-vindo ao projeto de aprendizado prático de **RabbitMQ com C#, ASP.NET Core e persistência real no MySQL**!

Este projeto foi construído sobre um **cenário real de E-Commerce (Processamento de Pedidos e Checkout)**, projetado para você entender na prática como mensageria assíncrona e persistência em banco relacional trabalham juntas em aplicações de alta performance.

---

## 🎯 O Cenário Real: Por que usar RabbitMQ + MySQL?

Imagine que um cliente clique em **"Finalizar Compra"** no seu e-commerce:

### ❌ O Problema do Fluxo Síncrono Tradicional (Sem Mensageria)
1. A API recebe a requisição HTTP.
2. Salva no banco de dados.
3. Conecta à operadora de cartão de crédito e espera a resposta (**1.5s**).
4. Envia o e-mail de confirmação (**1.0s**).
5. A API responde `200 OK` ao cliente após **~3.5 a 5 segundos de espera**.

**Riscos:**
- Se o gateway de pagamento ou servidor de e-mail estiver lento, o checkout trava.
- Milhares de clientes simultâneos esgotam a capacidade do servidor Web (Thread Starvation).

---

### ✅ A Solução Orientada a Eventos com RabbitMQ + MySQL
1. A API recebe a requisição, salva o pedido no MySQL (`banco-teste`) com status `Pending` e publica o evento `OrderCreatedEvent` no RabbitMQ.
2. A API responde imediatamente `201 Created` em **~15 milissegundos**!
3. O RabbitMQ entrega a mensagem para workers em background de forma assíncrona:
   - **Worker 1 (Pagamento):** Atualiza status para `Processing`, processa o pagamento, atualiza no MySQL para `Approved` ou `Rejected` e confirma o processamento (`BasicAckAsync`).
   - **Worker 2 (Notificação):** Envia o e-mail de confirmação ao cliente de forma concorrente e isolada.

---

## 🗄️ Estrutura do Banco de Dados MySQL

As tabelas são criadas e gerenciadas automaticamente pelo Entity Framework Core (Pomelo MySQL):

1. **`orders`**: Dados principais do pedido, total, status atual, cliente (`customer_name`, `customer_email`, etc.) e datas.
2. **`order_items`**: Itens do pedido (produto, quantidade, preço unitário, total).
3. **`order_status_history`**: Linha do tempo de todas as transições de status (`Pending` ➡️ `Processing` ➡️ `Approved`).

---

## 🏗️ Arquitetura do Fluxo

```text
[ Cliente / Frontend ]
          │ (POST /api/orders)
          ▼
┌─────────────────────────────────────────┐
│           Web API (Producer)            │
│  - Salva Pedido no MySQL (Pending)      │
│  - Publica OrderCreatedEvent na Exchange │
└──────────────────┬──────────────────────┘
                   │
                   ▼ (AMQP 5672)
┌────────────────────────────────────────────────────────┐
│                   RabbitMQ Broker                      │
│                                                        │
│   Exchange: "orders.exchange" (Topic)                  │
│       ├── (routingKey: "order.created")                │
│       │        ▼                                       │
│       │   [ Fila: order.processing.queue ]             │
│       │                                                │
│       └── (routingKey: "order.created")                │
│                ▼                                       │
│           [ Fila: order.notification.queue ]           │
└──────────────────┬───────────────────┬─────────────────┘
                   │                   │
                   ▼                   ▼
┌───────────────────────────┐   ┌───────────────────────────┐
│  OrderProcessingConsumer  │   │ OrderNotificationConsumer │
│  - MySQL: -> Processing   │   │ - Envia E-mail            │
│  - Simula Pagamento       │   │ - BasicAck                │
│  - MySQL: -> Approved     │   └───────────────────────────┘
│  - BasicAck               │
└───────────────────────────┘
```

---

## 🚀 Como Executar e Testar

### 1. Iniciar o RabbitMQ via Docker Compose
No terminal, na pasta `RabbitMQProject`:
```bash
docker compose up -d rabbitmq
```

> 🌐 **Acesse o Painel Web do RabbitMQ:**
> - URL: [http://localhost:15672](http://localhost:15672)
> - **Usuário:** `guest` | **Senha:** `guest`

---

### 2. Rodar a Web API em C#
```bash
dotnet run --project RabbitMQProject/RabbitMQProject
```

A API estará disponível em:
- 📖 **Scalar Interactive UI:** [http://localhost:5121/scalar/v1](http://localhost:5121/scalar/v1) ou [http://localhost:5121](http://localhost:5121)

---

### 3. Testar o Fluxo Completo

#### Teste A: Criar um pedido assíncrono (RabbitMQ)
Execute a requisição `POST /api/orders` via Scalar ou arquivo `RabbitMQProject.http`:
```json
{
  "customerName": "Joao Marcelo",
  "customerEmail": "joao@exemplo.com",
  "customerPhone": "+55 11 98765-4321",
  "items": [
    {
      "productId": "PROD-888",
      "productName": "Cadeira Ergonômica",
      "quantity": 1,
      "unitPrice": 1200.00
    }
  ]
}
```

#### Teste B: Consultar o pedido após 2 segundos
Faça um `GET /api/orders/{id}` e veja que o status foi atualizado no MySQL de `Pending` ➡️ `Processing` ➡️ `Approved` com todo o histórico auditado!

---

## 🏆 Missões & Desafios Práticos

1. **Dead Letter Queue (DLQ):** Configure uma exchange e fila DLQ (`order.deadletter.queue`) para capturar pedidos com erro ou pagamento recusado (ex: pedidos > R$ 50.000).
2. **Nova Fila de Nota Fiscal:** Crie um consumidor `OrderInvoiceConsumer` ouvindo a fila `order.invoice.queue` para simular geração de NF-e.
3. **Retry com Backoff:** Implementar política de retentativas antes de enviar a mensagem para a DLQ.
