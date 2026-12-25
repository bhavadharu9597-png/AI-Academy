# AI Academy

A local personal study application built with React, Tailwind CSS, Monaco, Recharts, ASP.NET Core 9, EF Core, JWT and PostgreSQL. The app includes one course with 12 modules, 36 chapters, 136 topic pages, 136 Python exercises and 952 question records. A topic combines a short lesson, a worked example, a coding check and a five-question assessment.

## Windows 11 quick start

1. Install Docker Desktop with the WSL 2 backend and Linux containers. Start it and wait for the engine to be ready. Use a recent Docker Compose v2 with the --wait option. Internet access is needed to download packages and images.
2. Extract the whole ZIP into a writable folder, for example C:\Projects\AI-Academy. Keep the files together.
3. Double-click Start-Academy.cmd. The first build can take several minutes. It creates a private .env, pulls the Python image, builds the services, runs migrations, seeds the course and opens http://localhost:8080.
4. Choose “New here? Create an account”. Use a unique password of 10–128 characters. Email is a local account identifier. There is no email verification or password recovery service.
5. Start the first lesson. In practice, x is already defined. Submit print(x * 2) to check your first program, then try the assessment. Four correct answers out of five unlock the next topic.

Linux or macOS with Docker Compose and OpenSSL can run `sh start.sh` from this directory. Both launchers assume the Docker daemon provides a Unix socket at /var/run/docker.sock on the Linux engine. On Windows you only need Docker Desktop, not local copies of Node, .NET, Python or PostgreSQL.

## Daily use and backups

Open a terminal in the extracted folder. Use `docker compose stop` to stop the app and `docker compose start` to resume. Reopen http://localhost:8080 after startup. After source or environment changes run `docker compose up --build -d`. Check status with `docker compose ps` and logs with `docker compose logs --tail 60`.

PostgreSQL stores accounts, attempts, lesson progress, submissions, time and module achievements in the academy-data volume. Keep .env private and backed up. Do not delete the database volume or run compose down with the volumes option unless you intend to erase progress. To back up the database, run these commands from the project folder and store the resulting file privately.

```sh
docker compose exec -T db pg_dump -U academy -d academy -Fc -f /tmp/academy.dump
docker compose cp db:/tmp/academy.dump ./academy.dump
```

## What is included

- Dashboard, course and module navigation, gated lessons, editor, randomized quizzes, feedback, scores, profile, dark mode and responsive navigation.
- Curriculum in backend/course.json. The 124 concept lessons are introductory worked examples. The final 12 projects are briefs for independent builds with one auto-graded component each. They do not contain finished project repos or a system for grading full applications.
- Standard-library Python exercises demonstrate underlying operations. Framework lessons use simplified calculations. Training actual neural networks, running GPU workloads, installing packages and building full projects happen outside the editor.
- Run checks the example. Submit checks three input cases. The solution can be viewed on request. A five-item quiz is sampled from seven structured questions per topic. The separate coding gate is mandatory. Quizzes use exact trimmed answers for output questions. Some formats repeat across topics.
- Stages are 0 locked, 1 available, 2 in progress, 3 lesson completed, 4 assessment pending, 5 passed. The server checks the authenticated account on every action. A reviewed lesson is self-attested. Successful coding tests and quiz scores are server evaluated. Repeated attempts cannot erase previous passes.
- Study time uses 30-second visible-tab heartbeats on topic pages. Daily boundaries use UTC. Timing is approximate. Session tokens last 12 hours and are held in session storage. Signing out invalidates all current sessions for this account.
- To enable the optional tutor, install Ollama on the host and pull a model, for example `ollama pull qwen2.5:1.5b`. Add `OLLAMA_MODEL=qwen2.5:1.5b` to .env on its own line. The server expects Ollama at http://host.docker.internal:11434. Override OLLAMA_URL if necessary. Ensure only your trusted local network path can reach that endpoint. Run `docker compose up -d` to refresh settings. Each request includes the current lesson and your question. Paste the relevant code explicitly. Messages are displayed for the current page visit only. Answers can be wrong and cannot unlock lessons.

## Architecture and local security

The academy service builds the frontend separately and serves its static build alongside the API. All API endpoints use the same origin. The browser never receives signing keys, private test sets or the question bank. The course file is server-side and authoritative. Its relational seed is imported on the first empty database startup. Keep published IDs stable. For later curriculum edits update the database mirror using an explicit migration. The application is for a single local household, with no public administration, password recovery or refresh tokens.

**Keep this deployment private.** .NET 9 is out of support. The local HTTP binding is loopback only. The trusted runner controller mounts the Docker socket, which gives it administrative control of the Docker daemon. Never expose that controller, mount the socket in job containers or run untrusted copies of controller code. Use a dedicated development machine or VM for stronger isolation. The child containers do not receive credentials, host mounts or network access. They have a read-only filesystem, an unprivileged user, dropped capabilities, a CPU limit, 128 MB memory, a process limit, an 8 KB output cap and a five-second timeout. Standard containers share a kernel. This setup is unsuitable for a public hostile-code service. A compatible Linux host with gVisor already configured can set SANDBOX_RUNTIME=runsc in .env. The default is Docker's normal runtime.

## Development and tests

- frontend/src/main.jsx holds navigation and dashboard, Study.jsx handles lesson and quiz views, Editor.jsx loads Monaco locally. Use Node 22, `npm ci`, then `npm run build` or `npm run dev` inside frontend. The dev proxy expects the API on port 5080.
- backend/Controllers handles requests, Services contains grading, Domain contains entities, Persistence contains the repository, EF context and migrations. Run `dotnet build` inside backend with the .NET 9 SDK. For separate development set DB to an Npgsql connection string, JWT_KEY to a random 64-character secret, RUNNER_KEY and RUNNER_URL to a trusted private controller, then use `dotnet run --urls http://127.0.0.1:5080`. The Compose network handles these connections automatically when using the launchers.
- With the stack running, use `python tests/smoke.py` from the root. The test creates a fresh disposable account in the running database. It checks locks, failed submissions, assessment prerequisites, a failed quiz, an exact 80% pass, replay rejection, preservation of best scores and sign-out. No existing learners are changed.
- Use `python tests/catalog.py` to validate the bundled course data. It checks structure only and never executes code.
- If the editor reports an unavailable runner, check `docker compose logs runner`, verify Linux container mode and rerun `docker pull python:3.12-alpine`. If the database password fails, restore the .env used when the volume was created. If port 8080 is busy, stop the conflicting app or change the host port in compose.yaml and open the updated local URL manually.

## Verification scope

The release backend and production frontend were built separately. Database and API tests used local PostgreSQL with a test double for the runner. The packaged Windows launcher, Docker end-to-end execution, and live Ollama connection require verification on a Docker host. The smoke test uses the actual controller when run against the packaged stack.
