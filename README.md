# EDISON 🚗⚡

**EDISON** is a distributed system designed to manage electric vehicle reservations, sales, and payments. Developed in three stages, the project integrates multiple services through gRPC, RabbitMQ, REST APIs, WebSockets, and Webhooks, using asynchronous programming with .NET and Docker for containerization.

The system applies distributed systems concepts, including custom communication protocol design, concurrency and synchronization management, automated sales receipt generation, and real-time business analytics.

---

## Architecture

The system follows a distributed architecture composed of multiple services responsible for different business operations, communicating through synchronous and asynchronous mechanisms.

## Tech Stack

### Backend
- C#
- .NET
- gRPC
- REST APIs
- WebSockets
- Webhooks

### Messaging & Communication
- RabbitMQ
- TCP/IP Sockets
- Custom Communication Protocol

### Database & Infrastructure
- MySQL
- Docker
- Docker Compose

## Key Features

- Electric vehicle catalog management
- User registration and authentication
- Vehicle reservation lifecycle management
- Sales and payment processing
- Asynchronous inter-service communication
- Real-time updates through WebSockets
- Event-driven messaging with RabbitMQ
- Automated sales receipt generation
- Payment notification handling
- Real-time business analytics
- Concurrency and synchronization management

## Software Engineering Practices

- Distributed Systems Architecture
- Asynchronous Programming with Tasks
- Concurrent Programming
- Inter-process Communication
- Event-Driven Architecture
- Service Integration
- Docker-based Containerization
- Idempotent Operations

## Development Stages

The project evolved through three development stages, progressively introducing distributed communication mechanisms, asynchronous execution, persistence, containerization, and service integration.

## Academic Context

Developed as part of the **Programming of Networks** course at **Universidad ORT Uruguay**, applying distributed systems concepts, network communication protocols, asynchronous programming, and service-oriented architecture.
