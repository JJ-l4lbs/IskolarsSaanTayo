/**
 * seed-places-from-json.mjs
 * ---------------------------------------------------------------------------
 * Legacy data-migration helper for Iskolar's Saan Tayo?
 *
 * Imports the desktop app fixtures in `data/places/places.json` (dictionary
 * keyed, legacy `placeId` based) into the Supabase `public.places` table and
 * uploads referenced images from `data/place-images/` into the public-read
 * `place-images` Storage bucket.
 *
 * Usage:
 *   node scripts/seed-places-from-json.mjs --dry-run   (default)
 *   node scripts/seed-places-from-json.mjs --apply
 *
 * --dry-run  Prints a sanitized `insert ... on conflict (id) do nothing`
 *            preview on stdout. No network access, no secrets required.
 * --apply    Requires SUPABASE_URL and SUPABASE_SERVICE_ROLE_KEY in the
 *            environment. Uploads images, then upserts rows through PostgREST.
 *
 * Requires Node.js >= 22. Zero third-party dependencies.
 *
 * SECURITY: the service role key bypasses Row Level Security and must never be
 * committed, bundled into `IskolarsSaanTayo.Web`, or shipped to a browser.
 * ---------------------------------------------------------------------------
 */

import { createHash } from 'node:crypto';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { dirname, extname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const SCRIPT_DIRECTORY = dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = resolve(SCRIPT_DIRECTORY, '..');
const PLACES_JSON_PATH = join(REPO_ROOT, 'data', 'places', 'places.json');
const PLACE_IMAGES_DIRECTORY = join(REPO_ROOT, 'data', 'place-images');

const BUCKET_ID = 'place-images';
const DEFAULT_LATITUDE = 14.5975;
const DEFAULT_LONGITUDE = 121.0107;
const PUP_MAIN_CAMPUS = { latitude: DEFAULT_LATITUDE, longitude: DEFAULT_LONGITUDE };
const MAX_CAMPUS_RADIUS_METERS = 1000;
const EARTH_MEAN_RADIUS_METERS = 6371000;

const CATEGORIES = ['Chill & Fun', 'Study Nook', 'Food Trip'];
const BUDGETS = [
  'Petsa de Peligro (₱1–100)',
  'Sakto Lang (₱100–150)',
  'Treat Yourself (₱150+)',
];
const VENUE_TYPES = ['Air-Conditioned', 'Open Air'];

const PLACE_COLUMNS = [
  'id',
  'name',
  'category',
  'description',
  'photo_url',
  'budget',
  'venue_type',
  'has_wifi',
  'has_charging',
  'accepts_cash',
  'accepts_online_payment',
  'latitude',
  'longitude',
  'address',
];

const IMAGE_CONTENT_TYPES = new Map([
  ['.jpg', 'image/jpeg'],
  ['.jpeg', 'image/jpeg'],
  ['.png', 'image/png'],
  ['.webp', 'image/webp'],
]);

const UUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

class SeedError extends Error {}

function parseArguments(argv) {
  const flags = new Set(argv);

  for (const flag of flags) {
    if (flag !== '--dry-run' && flag !== '--apply') {
      throw new SeedError(`Unknown argument "${flag}". Supported: --dry-run, --apply.`);
    }
  }

  if (flags.has('--apply') && flags.has('--dry-run')) {
    throw new SeedError('Choose either --dry-run or --apply, not both.');
  }

  return { apply: flags.has('--apply') };
}

function loadLegacyPlaces() {
  if (!existsSync(PLACES_JSON_PATH)) {
    throw new SeedError(`Missing legacy data file: ${PLACES_JSON_PATH}`);
  }

  let parsed;
  try {
    parsed = JSON.parse(readFileSync(PLACES_JSON_PATH, 'utf8'));
  } catch (error) {
    throw new SeedError(`Could not parse ${PLACES_JSON_PATH}: ${error.message}`);
  }

  if (Array.isArray(parsed)) {
    return parsed.map((record, index) => [String(index), record]);
  }

  if (parsed === null || typeof parsed !== 'object') {
    throw new SeedError(`${PLACES_JSON_PATH} must contain a JSON object or array.`);
  }

  return Object.entries(parsed);
}

function deterministicUuid(seed) {
  const digest = createHash('sha1').update(`iskolars-saan-tayo:${seed}`).digest();
  const bytes = Buffer.from(digest.subarray(0, 16));
  bytes[6] = (bytes[6] & 0x0f) | 0x50;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  const hex = bytes.toString('hex');

  return [
    hex.slice(0, 8),
    hex.slice(8, 12),
    hex.slice(12, 16),
    hex.slice(16, 20),
    hex.slice(20, 32),
  ].join('-');
}

function resolvePlaceId(record, dictionaryKey) {
  const candidate = typeof record?.placeId === 'string' ? record.placeId.trim() : '';

  if (UUID_PATTERN.test(candidate)) {
    return candidate.toLowerCase();
  }

  const fallbackSeed = candidate.length > 0 ? candidate : dictionaryKey;
  console.warn(
    `[warn] Place "${record?.name ?? dictionaryKey}" has no valid UUID placeId; ` +
      `deriving deterministic UUID from "${fallbackSeed}".`,
  );

  return deterministicUuid(fallbackSeed);
}

function normalizeText(value, fallback = '') {
  return typeof value === 'string' ? value : fallback;
}

function normalizeCoordinate(value, fallback, label) {
  if (value === null || value === undefined || value === '') {
    console.warn(`[warn] Missing ${label}; defaulting to PUP Main Campus (${fallback}).`);
    return fallback;
  }

  const numeric = typeof value === 'number' ? value : Number(value);

  if (!Number.isFinite(numeric)) {
    console.warn(`[warn] Non-numeric ${label} "${value}"; defaulting to PUP Main Campus (${fallback}).`);
    return fallback;
  }

  return numeric;
}

function toRadians(degrees) {
  return (degrees * Math.PI) / 180;
}

function distanceMeters(lat1, lng1, lat2, lng2) {
  const deltaLat = toRadians(lat2 - lat1);
  const deltaLng = toRadians(lng2 - lng1);
  const sinHalfLat = Math.sin(deltaLat / 2);
  const sinHalfLng = Math.sin(deltaLng / 2);
  const a =
    sinHalfLat * sinHalfLat +
    Math.cos(toRadians(lat1)) * Math.cos(toRadians(lat2)) * sinHalfLng * sinHalfLng;
  const clamped = Math.min(Math.max(a, 0), 1);

  return EARTH_MEAN_RADIUS_METERS * 2 * Math.atan2(Math.sqrt(clamped), Math.sqrt(1 - clamped));
}

function warnOnUnknownConstant(value, allowed, label, name) {
  if (!allowed.includes(value)) {
    console.warn(
      `[warn] Place "${name}" has ${label} "${value}", which is not one of: ${allowed.join(' | ')}.`,
    );
  }
}

function normalizePlace(record, dictionaryKey) {
  const name = normalizeText(record?.name).trim();

  if (name.length === 0) {
    console.warn(`[warn] Skipping record "${dictionaryKey}" because it has no name.`);
    return null;
  }

  const id = resolvePlaceId(record, dictionaryKey);
  const category = normalizeText(record?.category);
  const budget = normalizeText(record?.budget);
  const venueType = normalizeText(record?.venueType);
  const latitude = normalizeCoordinate(record?.latitude, DEFAULT_LATITUDE, `latitude for "${name}"`);
  const longitude = normalizeCoordinate(record?.longitude, DEFAULT_LONGITUDE, `longitude for "${name}"`);

  warnOnUnknownConstant(category, CATEGORIES, 'category', name);
  warnOnUnknownConstant(budget, BUDGETS, 'budget', name);
  warnOnUnknownConstant(venueType, VENUE_TYPES, 'venue type', name);

  if (latitude < -90 || latitude > 90) {
    console.warn(`[warn] Place "${name}" has an out-of-range latitude; using PUP Main Campus.`);
  }

  if (longitude < -180 || longitude > 180) {
    console.warn(`[warn] Place "${name}" has an out-of-range longitude; using PUP Main Campus.`);
  }

  const safeLatitude = latitude >= -90 && latitude <= 90 ? latitude : DEFAULT_LATITUDE;
  const safeLongitude = longitude >= -180 && longitude <= 180 ? longitude : DEFAULT_LONGITUDE;
  const distance = distanceMeters(
    PUP_MAIN_CAMPUS.latitude,
    PUP_MAIN_CAMPUS.longitude,
    safeLatitude,
    safeLongitude,
  );

  if (distance > MAX_CAMPUS_RADIUS_METERS) {
    console.warn(
      `[warn] Place "${name}" is ${Math.round(distance)} m from PUP Main Campus ` +
        `(radius limit ${MAX_CAMPUS_RADIUS_METERS} m); it will not appear on the campus map.`,
    );
  }

  return {
    id,
    name,
    category,
    description: normalizeText(record?.description),
    photoUrl: normalizeText(record?.photoUrl).trim(),
    budget,
    venueType,
    hasWifi: Boolean(record?.hasWifi),
    hasCharging: Boolean(record?.hasCharging),
    acceptsCash: Boolean(record?.acceptsCash),
    acceptsOnlinePayment: Boolean(record?.acceptsOnlinePayment),
    latitude: safeLatitude,
    longitude: safeLongitude,
    address: normalizeText(record?.address).trim(),
  };
}

function buildPlaces() {
  const entries = loadLegacyPlaces();
  const places = [];
  const seenIds = new Map();

  entries.forEach(([dictionaryKey, record]) => {
    const place = normalizePlace(record, dictionaryKey);

    if (place === null) {
      return;
    }

    const previous = seenIds.get(place.id);

    if (previous !== undefined) {
      console.warn(`[warn] Skipping duplicate place id "${place.id}" (from "${dictionaryKey}").`);
      return;
    }

    seenIds.set(place.id, dictionaryKey);
    places.push(place);
  });

  return places;
}

function sqlLiteral(value) {
  if (value === null || value === undefined) {
    return 'null';
  }

  if (typeof value === 'boolean') {
    return value ? 'true' : 'false';
  }

  if (typeof value === 'number') {
    return Number.isFinite(value) ? String(value) : 'null';
  }

  // Collapse control characters so every row stays on a single preview line.
  const sanitized = String(value).replace(/[\u0000-\u001f\u007f]/g, ' ');

  return `'${sanitized.replace(/'/g, "''")}'`;
}

function buildInsertSql(places) {
  const rows = places.map((place) => {
    const values = [
      place.id,
      place.name,
      place.category,
      place.description,
      place.photoUrl,
      place.budget,
      place.venueType,
      place.hasWifi,
      place.hasCharging,
      place.acceptsCash,
      place.acceptsOnlinePayment,
      place.latitude,
      place.longitude,
      place.address,
    ];

    return `    (${values.map(sqlLiteral).join(', ')})`;
  });

  return [
    '-- Generated by scripts/seed-places-from-json.mjs',
    `-- Source: data/places/places.json (${places.length} place(s))`,
    '-- Preview only: no network calls were made and no secrets are included.',
    `insert into public.places (${PLACE_COLUMNS.join(', ')})`,
    'values',
    rows.join(',\n'),
    'on conflict (id) do nothing;',
  ].join('\n');
}

function printDryRun(places) {
  process.stdout.write(`${buildInsertSql(places)}\n`);
}

function readImageDirectory() {
  if (!existsSync(PLACE_IMAGES_DIRECTORY)) {
    return [];
  }

  return readdirSync(PLACE_IMAGES_DIRECTORY, { withFileTypes: true })
    .filter((entry) => entry.isFile())
    .map((entry) => entry.name);
}

function resolveImageFile(photoUrl, imageFiles) {
  if (photoUrl.length === 0) {
    return null;
  }

  const basename = photoUrl.split(/[\\/]/).pop() ?? '';

  if (basename.length === 0) {
    return null;
  }

  const match = imageFiles.find((file) => file.toLowerCase() === basename.toLowerCase());

  return match === undefined ? null : join(PLACE_IMAGES_DIRECTORY, match);
}

function requireEnvironment() {
  const url = (process.env.SUPABASE_URL ?? '').trim().replace(/\/+$/, '');
  const serviceRoleKey = (process.env.SUPABASE_SERVICE_ROLE_KEY ?? '').trim();

  if (url.length === 0 || serviceRoleKey.length === 0) {
    throw new SeedError(
      '--apply requires the SUPABASE_URL and SUPABASE_SERVICE_ROLE_KEY environment variables. ' +
        'Set them in your shell (never commit them) and re-run. ' +
        'Use --dry-run to preview the SQL without network access.',
    );
  }

  return { url, serviceRoleKey };
}

async function uploadImage(environment, filePath, fileName) {
  const contentType = IMAGE_CONTENT_TYPES.get(extname(fileName).toLowerCase());

  if (contentType === undefined) {
    console.warn(`[warn] Skipping unsupported image type "${fileName}".`);
    return null;
  }

  const endpoint = `${environment.url}/storage/v1/object/${BUCKET_ID}/${encodeURIComponent(fileName)}`;
  const response = await fetch(endpoint, {
    method: 'POST',
    headers: {
      apikey: environment.serviceRoleKey,
      authorization: `Bearer ${environment.serviceRoleKey}`,
      'content-type': contentType,
      'cache-control': 'max-age=3600',
      'x-upsert': 'true',
    },
    body: readFileSync(filePath),
  });

  if (!response.ok) {
    const detail = await response.text().catch(() => '');
    throw new SeedError(`Upload failed for "${fileName}" (${response.status}): ${detail}`);
  }

  return `${environment.url}/storage/v1/object/public/${BUCKET_ID}/${encodeURIComponent(fileName)}`;
}

async function applyPlaces(places) {
  const environment = requireEnvironment();
  const imageFiles = readImageDirectory();
  const failures = [];
  const uploadedUrls = new Map();

  for (const place of places) {
    const filePath = resolveImageFile(place.photoUrl, imageFiles);

    if (filePath === null) {
      if (place.photoUrl.length > 0) {
        console.warn(
          `[warn] Image "${place.photoUrl}" for "${place.name}" was not found in data/place-images/; ` +
            'photo_url will be cleared.',
        );
      }

      place.photoUrl = '';
      continue;
    }

    const fileName = filePath.split(/[\\/]/).pop() ?? '';

    try {
      if (!uploadedUrls.has(fileName)) {
        const publicUrl = await uploadImage(environment, filePath, fileName);
        uploadedUrls.set(fileName, publicUrl ?? '');
        console.log(`[ok] Uploaded image ${fileName}`);
      }

      place.photoUrl = uploadedUrls.get(fileName) ?? '';
    } catch (error) {
      failures.push(error.message);
      console.error(`[error] ${error.message}`);
      place.photoUrl = '';
    }
  }

  const rows = places.map((place) => ({
    id: place.id,
    name: place.name,
    category: place.category,
    description: place.description,
    photo_url: place.photoUrl,
    budget: place.budget,
    venue_type: place.venueType,
    has_wifi: place.hasWifi,
    has_charging: place.hasCharging,
    accepts_cash: place.acceptsCash,
    accepts_online_payment: place.acceptsOnlinePayment,
    latitude: place.latitude,
    longitude: place.longitude,
    address: place.address,
  }));

  if (rows.length > 0) {
    const endpoint = `${environment.url}/rest/v1/places?on_conflict=id`;
    const response = await fetch(endpoint, {
      method: 'POST',
      headers: {
        apikey: environment.serviceRoleKey,
        authorization: `Bearer ${environment.serviceRoleKey}`,
        'content-type': 'application/json',
        prefer: 'resolution=merge-duplicates,return=minimal',
      },
      body: JSON.stringify(rows),
    });

    if (!response.ok) {
      const detail = await response.text().catch(() => '');
      throw new SeedError(`Upsert failed (${response.status}): ${detail}`);
    }
  }

  console.log(`[ok] Upserted ${rows.length} place(s) into public.places.`);

  if (failures.length > 0) {
    throw new SeedError(`${failures.length} image upload(s) failed. Re-run --apply after fixing them.`);
  }
}

async function main() {
  const { apply } = parseArguments(process.argv.slice(2));
  const places = buildPlaces();

  if (places.length === 0) {
    throw new SeedError('No importable places were found in data/places/places.json.');
  }

  if (apply) {
    await applyPlaces(places);
    return;
  }

  printDryRun(places);
}

main().catch((error) => {
  const message = error instanceof SeedError ? error.message : (error?.stack ?? String(error));
  console.error(`[error] ${message}`);
  process.exitCode = 1;
});
