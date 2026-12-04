# Demonstração rápida (Docker)

Só precisa do [Docker](https://docs.docker.com/get-docker/) instalado. Na pasta do projeto:

```bash
docker compose -f docker-compose.demo.yml up --build
```

Na primeira vez demora alguns minutos (compila o sistema). Quando aparecer a linha `Now listening on: http://[::]:8080`, abra **http://localhost:5006**.

O banco já vem com dados fictícios: 30 alunos, 6 professores, 4 turmas, notas, frequência, mensalidades, calendário, comunicados e uma grade de horários completa.

## Contas (senha de todas: `Escola@123`)

| Perfil | E-mail | O que ver |
|---|---|---|
| Administrador | `funcionario@escola.test` | tudo, inclusive Configurações e Registro de ações |
| Coordenação | `coordenacao.demo@demo.test` | Horários (grade manual e **gerador automático**), turmas, desempenho |
| Secretaria | `secretaria.demo@demo.test` | matrículas, alunos, turmas |
| Financeiro | `financeiro.demo@demo.test` | cobranças, inadimplência, recibos |
| Responsável | `responsavel@escola.test` | boletim, mensalidades, horário do filho |
| Aluno | `aluno@escola.test` | boletim, sala de aula, horário |
| Professor | `professor@escola.test` | lançar notas, sala de aula, meu horário |

Sugestão de roteiro: entrar como **coordenação** → Horários → "Gerar automático" → Gerar sugestão → Aplicar.

## Comandos

```bash
docker compose -f docker-compose.demo.yml down        # para (os dados ficam)
docker compose -f docker-compose.demo.yml down -v     # para e apaga o banco (recomeça do zero)
```

Aviso: é só para demonstração (modo Development, contas de teste com senha conhecida). Não publique na internet.
