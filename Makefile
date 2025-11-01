COMPOSE = docker compose

up:
	$(COMPOSE) up --build

up-detached:
	$(COMPOSE) up --build -d

down:
	$(COMPOSE) down --remove-orphans

logs:
	$(COMPOSE) logs -f --tail=100

build:
	$(COMPOSE) build

reseed:
	$(COMPOSE) down --volumes --remove-orphans
	$(COMPOSE) up --build -d db

ps:
	$(COMPOSE) ps

test:
	$(COMPOSE) run --rm tester ./smoke.sh

.PHONY: up up-detached down logs build reseed ps test
