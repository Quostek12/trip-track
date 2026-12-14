# TripTrack

TripTrack is a web application designed to simplify trip planning, route calculation, and destination management using interactive vector maps.

The project follows a modular architecture based on microfrontends and microservices, allowing independent development and deployment of application modules.

## Features

- Trip creation and management.
- Interactive and customizable vector maps.
- Adding, removing, and dragging waypoints.
- Automatic route calculation using Valhalla.
- Travel distance and estimated duration calculation.
- Multiple transportation modes.
- Saving routes and browsing trip history.
- Customizable map styles and application themes.

## Technology Stack

### Frontend

- Angular & TypeScript
- Nx & Native Federation
- Angular Signals & NgRx SignalStore
- SCSS
- Bun
- MapLibre GL JS & PMTiles

### Backend

- C# & ASP.NET Core Web API
- .NET Aspire
- Entity Framework Core
- PostgreSQL

### Infrastructure

- Docker & Docker Compose
- Nginx – static vector map hosting
- Valhalla – route calculation engine
- OpenStreetMap – geographical data provider

## Architecture

The frontend consists of a central Shell application and independent, domain-oriented microfrontends. Backend microservices are orchestrated using .NET Aspire.

Map rendering is handled entirely on the client side, while route calculations are performed by a self-hosted Valhalla instance.

## Prerequisites

- Node.js
- Bun
- .NET SDK
- Docker & Docker Compose

## Project Status

**Under active development.**

The project is being developed as a functional prototype focused on modern web architecture, reactive state management, and self-hosted geographical services.
