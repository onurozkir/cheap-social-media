# Social Media Guide for the Penniless

This project contains the source code for the blog post titled ["Social Media Guide for the Penniless"](https://onurozkir.com/blogs/ucuz-yollu-sosyal-medya-olusturma-rehberi).

The project features a .NET Core-based microservices architecture, utilizing components such as PostgreSQL, Redis, and RabbitMQ.

## Requirements

To run this project, you need to have the following tools installed on your machine:

*   [Docker Desktop](https://www.docker.com/products/docker-desktop) (or Docker Engine + Docker Compose)
*   [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Optional for local development)

## Running the Project (Docker Compose)

The fastest and easiest method is to use Docker Compose. This will automatically spin up all dependencies (Database, Redis, RabbitMQ).

1.  Clone the repository:
    ```bash
    git clone https://github.com/onurozkir/cheap-social-media.git
    cd cheap-social-media
    ```

2.  Start the services with Docker Compose:
    ```bash
    docker-compose up --build
    ```

    This command will start the API service with 10 replicas (instances).

3.  Accessing the services:
    *   **API:** `http://localhost:8080-8089` (Any port in this range)
    *   **PostgreSQL:** `localhost:5432`
    *   **Redis:** `localhost:6379`
    *   **RabbitMQ Management:** `http://localhost:15672` (Username/Password is default or `guest`/`guest`)

## Kubernetes (Optional)

If you wish to test the project on Kubernetes (e.g., Minikube or Docker Desktop Kubernetes):

1.  Apply the deployment file:
    ```bash
    kubectl apply -f k8s-deployment.yaml
    ```
    
    *Note: You may need to ensure the database and other dependencies are accessible within the Kubernetes environment or adjust `k8s-deployment.yaml` accordingly.*

## License

This project is licensed under the MIT License. See the `LICENSE` file for details.
