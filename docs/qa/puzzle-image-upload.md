# Puzzle image upload checks

Run `node apps/web/scripts/check-puzzle-upload.mjs` against the local API on port 5228. It uses two independent, disposable guest cookies and private rooms. It checks JPEG/PNG/WebP upload and byte-for-byte retrieval, applying the uploaded image, guest visibility, invalid/oversized/truncated files, owner permissions, missing assets, and cross-room asset references. Test rooms expire normally. The script refuses non-local API hosts.

Also exercise the actual browser: create a room with a selected image; inspect its reference and pieces; upload a different image in Game rules; save it for the next puzzle and verify the current image stays unchanged; start it now; reload; and inspect it from an independent invited guest. Test the file picker and invalid-file error as well. API checks alone do not establish browser or mobile touch behavior.

## Writable storage in local Docker

`ops/compose.yaml` has an optional `api` profile. With the database password set in the repository's private `.env`, run `docker compose --env-file .env -f ops/compose.yaml --profile api up -d --build`. Apply database migrations before using the API, and stop an older manually started API on port 5228 before switching to this profile.

The local image volume is `moveandmute-puzzle-images-local`. The production image creates `/app/uploads/puzzles` with the API user's ownership before mounting its persistent volume. For a manually started development container with the source mounted read-only at `/app`, mount the image volume at a separate writable location such as `/puzzle-images` and set `PuzzleImages__StoragePath=/puzzle-images`. Mounting storage underneath a read-only source directory can prevent Docker from even creating its mountpoint. Keep the volume across container replacement; back it up together with PostgreSQL image metadata.
