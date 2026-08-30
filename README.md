# 🐇 RabbitMQ Project - E-Commerce Order Processing (ASP.NET Core Web API)

Projeto prático em **C# (.NET 10)** para estudo e domínio de mensageria assíncrona com **RabbitMQ**.

---

## 🎯 Cenário de Negócio
Simulação do fluxo de **Checkout de Pedidos em um E-commerce**, demonstrando como desacoplar a API web dos serviços pesados de processamento de pagamentos e envio de notificações em tempo real.

---

## ⚡ Início Rápido

### 1. Subir o RabbitMQ
```bash
cd RabbitMQProject
docker compose up -d rabbitmq
```
- **Painel de Controle do RabbitMQ:** [http://localhost:15672](http://localhost:15672) (Usuário: `guest` / Senha: `guest`)

### 2. Rodar a Web API
```bash
dotnet run --project RabbitMQProject/RabbitMQProject
```
- **Documentação Interativa (Scalar):** [http://localhost:5121/scalar/v1](http://localhost:5121/scalar/v1)

### 3. Guia Completo da Missão
Consulte o arquivo detalhado com o passo a passo, explicação dos conceitos e desafios práticos em:
📖 **[`RabbitMQProject/MISSION_GUIDE.md`](RabbitMQProject/MISSION_GUIDE.md)**
