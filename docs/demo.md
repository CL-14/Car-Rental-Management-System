# Running the public demo

The demo uses `docker-compose.yml` plus `docker-compose.demo.yml`. The demo file adds:

- one-click sign-in buttons and a banner saying changes reset every night
- a database kept in memory, so restarting the `api` container brings back fresh demo data
- read-only containers with no extra privileges, and limits on memory, CPU and processes
- a port only the server itself can reach (`127.0.0.1:8090`); a Cloudflare Tunnel publishes it

## Start it

```bash
git clone https://github.com/CL-14/Car-Rental-Management-System.git drivenow
cd drivenow
docker compose -p drivenow-demo -f docker-compose.yml -f docker-compose.demo.yml up -d --build
```

With Podman, use `podman compose` and the same arguments.
Check it on the server with `curl -I http://127.0.0.1:8090/login`.

## Reset it every night

Restarting the `api` container wipes the in-memory database, and the app fills it again on start-up.
With systemd, as the user that runs the containers:

`~/.config/systemd/user/drivenow-demo-reset.service`

```ini
[Unit]
Description=Reset the DriveNow demo data

[Service]
Type=oneshot
ExecStart=/usr/bin/podman restart drivenow-demo-api-1
```

`~/.config/systemd/user/drivenow-demo-reset.timer`

```ini
[Unit]
Description=Reset the DriveNow demo every night

[Timer]
OnCalendar=*-*-* 04:00:00
Persistent=true

[Install]
WantedBy=timers.target
```

```bash
systemctl --user daemon-reload
systemctl --user enable --now drivenow-demo-reset.timer
```

## Publish it

In Cloudflare Zero Trust, add a public hostname to the server's tunnel
(for example `drivenow.example.com`) that points to `http://127.0.0.1:8090`.
Add a rate-limiting rule for that hostname, so one visitor can't flood the demo.

## Update it

```bash
git pull
docker compose -p drivenow-demo -f docker-compose.yml -f docker-compose.demo.yml up -d --build
```
