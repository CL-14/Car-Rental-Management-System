# Running the public demo

The demo uses `docker-compose.yml` plus `docker-compose.demo.yml`. The demo file adds:

- one-click sign-in buttons and a banner saying changes reset every night
- a database kept in memory, so restarting the `api` container brings back fresh demo data
- read-only containers with no extra privileges, and limits on memory, CPU and processes
- a port only the server itself can reach (`127.0.0.1:8090`)
- an optional Cloudflare Tunnel container (`--profile tunnel`) that publishes the site without opening any port

## Start it

```bash
git clone https://github.com/CL-14/Car-Rental-Management-System.git drivenow
cd drivenow
echo "TUNNEL_TOKEN=<token from Cloudflare>" > .env   # only if you publish it, see below
chmod 600 .env
docker compose -p drivenow-demo -f docker-compose.yml -f docker-compose.demo.yml --profile tunnel up -d --build
```

Leave out `--profile tunnel` to run it without publishing it. With Podman, use `podman compose` and the same arguments.
Check it on the server with `curl -I http://127.0.0.1:8090/login`.

## Reset it every night

Restarting the `api` container wipes the in-memory database, and the app fills it again on start-up.
Add one line to the crontab of the user that runs Docker (`crontab -e`):

```
0 4 * * * docker restart drivenow-demo-api-1 >/dev/null 2>&1
```

That resets the demo at 04:00 every night. Docker starts the containers again after a reboot by itself.

## Publish it

1. In Cloudflare Zero Trust, go to Networks, then Tunnels, and create a tunnel for the demo only.
2. Copy its token into `.env` as shown above.
3. Add a public hostname (for example `drivenow.example.com`) with service `http://web:8080`.
   The tunnel container reaches the site by that name on the demo's private network.
4. Add a rate-limiting rule for that hostname, so one visitor can't flood the demo.

## Update it

```bash
git pull
docker compose -p drivenow-demo -f docker-compose.yml -f docker-compose.demo.yml --profile tunnel up -d --build
```
