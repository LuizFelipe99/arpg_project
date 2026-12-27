import { readFileSync, writeFileSync } from "node:fs";
import { deflateSync, inflateSync } from "node:zlib";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const FRAME = 256;
const SPIN_FRAMES = 16;
const OPAQUE = 40;
const EDGE_TRIM = 11;
const ROW_SMOOTHING = 7;
const OUTLINE = [30, 16, 14];
const OUTLINE_WIDTH = 3;
const SIDE_SHADE = 0.22;
const SAMPLES = 3;
const SEAM_BLEND = 0.42;
const HORNS = { lastRow: 78, sideRadius: 40 };
const SKINS = [
  { id: "archmage" },
  { id: "viking_raider", horns: HORNS },
  { id: "viking_frost", horns: HORNS },
  { id: "duelist_blade" },
  { id: "duelist_shadow" },
  { id: "ranger" },
  { id: "mage_void" },
  { id: "warrior_sun" },
  { id: "warrior_ronin" },
  { id: "archer_elf" },
  { id: "archer_raven" },
  { id: "archer_nomad" }
];
const skinsFolder = join(dirname(fileURLToPath(import.meta.url)), "..", "..", "assets", "skins");

function readPng(path) {
  const bytes = readFileSync(path);
  const width = bytes.readUInt32BE(16);
  const height = bytes.readUInt32BE(20);
  if (bytes[24] !== 8 || bytes[25] !== 6 || bytes[28] !== 0) {
    throw new Error(`${path}: esperado PNG RGBA de 8 bits sem entrelaçamento`);
  }

  const chunks = [];
  for (let offset = 8; offset < bytes.length;) {
    const length = bytes.readUInt32BE(offset);
    if (bytes.toString("latin1", offset + 4, offset + 8) === "IDAT") {
      chunks.push(bytes.subarray(offset + 8, offset + 8 + length));
    }
    offset += length + 12;
  }

  const raw = inflateSync(Buffer.concat(chunks));
  const stride = width * 4;
  const data = Buffer.alloc(stride * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)];
    for (let i = 0; i < stride; i++) {
      const left = i >= 4 ? data[y * stride + i - 4] : 0;
      const up = y > 0 ? data[(y - 1) * stride + i] : 0;
      const corner = y > 0 && i >= 4 ? data[(y - 1) * stride + i - 4] : 0;
      data[y * stride + i] = raw[y * (stride + 1) + 1 + i] + predict(filter, left, up, corner);
    }
  }
  return { width, height, data };
}

function predict(filter, left, up, corner) {
  if (filter === 0) return 0;
  if (filter === 1) return left;
  if (filter === 2) return up;
  if (filter === 3) return (left + up) >> 1;
  const estimate = left + up - corner;
  const distances = [Math.abs(estimate - left), Math.abs(estimate - up), Math.abs(estimate - corner)];
  if (distances[0] <= distances[1] && distances[0] <= distances[2]) return left;
  return distances[1] <= distances[2] ? up : corner;
}

function crc32(buffer) {
  let crc = ~0;
  for (const byte of buffer) {
    crc ^= byte;
    for (let bit = 0; bit < 8; bit++) crc = (crc >>> 1) ^ (crc & 1 ? 0xedb88320 : 0);
  }
  return ~crc >>> 0;
}

function writePng(path, { width, height, data }) {
  const stride = width * 4;
  const raw = Buffer.alloc((stride + 1) * height);
  for (let y = 0; y < height; y++) {
    raw[y * (stride + 1)] = 1;
    for (let i = 0; i < stride; i++) {
      raw[y * (stride + 1) + 1 + i] = data[y * stride + i] - (i >= 4 ? data[y * stride + i - 4] : 0);
    }
  }
  const chunk = (type, body) => {
    const tagged = Buffer.concat([Buffer.from(type, "latin1"), body]);
    const head = Buffer.alloc(4);
    const tail = Buffer.alloc(4);
    head.writeUInt32BE(body.length);
    tail.writeUInt32BE(crc32(tagged));
    return Buffer.concat([head, tagged, tail]);
  };
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header.set([8, 6, 0, 0, 0], 8);
  writeFileSync(path, Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
    chunk("IHDR", header),
    chunk("IDAT", deflateSync(raw, { level: 9 })),
    chunk("IEND", Buffer.alloc(0))
  ]));
}

function cropFrame(sheet, column, row) {
  const data = Buffer.alloc(FRAME * FRAME * 4);
  for (let y = 0; y < FRAME; y++) {
    const start = ((row * FRAME + y) * sheet.width + column * FRAME) * 4;
    sheet.data.copy(data, y * FRAME * 4, start, start + FRAME * 4);
  }
  return data;
}

function measureRows(frame) {
  const rows = [];
  for (let y = 0; y < FRAME; y++) {
    let left = -1;
    let right = -1;
    for (let x = 0; x < FRAME; x++) {
      if (frame[(y * FRAME + x) * 4 + 3] < OPAQUE) continue;
      if (left < 0) left = x;
      right = x;
    }
    rows.push(left < 0 ? null : { center: (left + right) / 2, radius: (right - left) / 2 });
  }
  return smoothRows(rows);
}

function smoothRows(rows) {
  return rows.map((row, y) => {
    if (!row) return null;
    let center = 0;
    let radius = 0;
    let total = 0;
    for (let offset = -ROW_SMOOTHING * 3; offset <= ROW_SMOOTHING * 3; offset++) {
      const neighbor = rows[y + offset];
      if (!neighbor) continue;
      const weight = Math.exp(-(offset * offset) / (2 * ROW_SMOOTHING * ROW_SMOOTHING));
      center += neighbor.center * weight;
      radius += neighbor.radius * weight;
      total += weight;
    }
    return { center: center / total, radius: Math.max(radius / total, 1) };
  });
}

function sample(frame, x, y) {
  const x0 = Math.floor(x);
  const ratio = x - x0;
  const result = [0, 0, 0, 0];
  for (const [column, weight] of [[x0, 1 - ratio], [x0 + 1, ratio]]) {
    if (column < 0 || column >= FRAME) continue;
    const index = (y * FRAME + column) * 4;
    const alpha = frame[index + 3] / 255 * weight;
    for (let channel = 0; channel < 3; channel++) result[channel] += frame[index + channel] * alpha;
    result[3] += alpha;
  }
  return result;
}

function turnFrame(front, back, angle, horns) {
  const data = new Float32Array(FRAME * FRAME * 4);
  for (let y = 0; y < FRAME; y++) {
    const frontRow = front.rows[y];
    const backRow = back.rows[y];
    if (!frontRow && !backRow) continue;
    const nearFront = (1 + Math.cos(angle)) / 2;
    const a = frontRow ?? backRow;
    const b = backRow ?? frontRow;
    const radius = a.radius * nearFront + b.radius * (1 - nearFront);
    const side = Math.sin(angle);
    const center = FRAME / 2
      + (a.center - front.axis) * Math.max(0, Math.cos(angle))
      + (b.center - back.axis) * Math.max(0, -Math.cos(angle));
    const isHornRow = horns && y <= horns.lastRow && radius > horns.sideRadius;
    const sideRadius = isHornRow ? horns.sideRadius : radius * 0.86;
    const width = radius + (sideRadius - radius) * side * side;
    for (let x = 0; x < FRAME; x++) {
      for (let s = 0; s < SAMPLES; s++) {
        const across = (x + (s + 0.5) / SAMPLES - 0.5 - center) / Math.max(1, width);
        if (Math.abs(across) >= 1) continue;
        const surface = Math.asin(across) + angle;
        const spot = Math.sin(surface);
        const trim = EDGE_TRIM * Math.abs(side);
        const frontColor = sampleFace(front.pixels, a, spot, trim, y);
        const backColor = sampleFace(back.pixels, b, -spot, trim, y);
        const color = blend(frontColor, backColor, measureFrontShare(Math.cos(surface), Math.abs(side)));
        const shade = 1 - SIDE_SHADE * across * across;
        const index = (y * FRAME + x) * 4;
        for (let channel = 0; channel < 3; channel++) data[index + channel] += color[channel] * shade / SAMPLES;
        data[index + 3] += color[3] / SAMPLES;
      }
    }
  }
  return outline(data);
}

function sampleFace(pixels, row, spot, trim, y) {
  return sample(pixels, row.center + spot * Math.max(1, row.radius - trim), y);
}

function measureFrontShare(depth, sideAmount) {
  const range = Math.max(0.01, SEAM_BLEND * sideAmount);
  const ratio = Math.min(1, Math.max(0, (depth + range) / (range * 2)));
  return ratio * ratio * (3 - 2 * ratio);
}

function blend(first, second, share) {
  return first.map((value, channel) => value * share + second[channel] * (1 - share));
}

function outline(source) {
  const result = Buffer.alloc(FRAME * FRAME * 4);
  for (let y = 0; y < FRAME; y++) {
    for (let x = 0; x < FRAME; x++) {
      const index = (y * FRAME + x) * 4;
      const alpha = source[index + 3];
      let edge = 0;
      for (let dy = -OUTLINE_WIDTH; dy <= OUTLINE_WIDTH; dy++) {
        for (let dx = -OUTLINE_WIDTH; dx <= OUTLINE_WIDTH; dx++) {
          const distance = Math.hypot(dx, dy);
          const nx = x + dx;
          const ny = y + dy;
          if (distance > OUTLINE_WIDTH || nx < 0 || ny < 0 || nx >= FRAME || ny >= FRAME) continue;
          edge = Math.max(edge, source[(ny * FRAME + nx) * 4 + 3] * Math.min(1, OUTLINE_WIDTH + 0.5 - distance));
        }
      }
      const total = alpha + edge * (1 - alpha);
      if (total <= 0) continue;
      for (let channel = 0; channel < 3; channel++) {
        result[index + channel] = Math.min(255, (source[index + channel] + OUTLINE[channel] * edge * (1 - alpha)) / total);
      }
      result[index + 3] = Math.round(total * 255);
    }
  }
  return result;
}

function describe(pixels) {
  const rows = measureRows(pixels);
  return { pixels, rows, axis: findAxis(rows) };
}

function findAxis(rows) {
  const feet = rows.filter(row => row).slice(-14);
  return feet.reduce((sum, row) => sum + row.center, 0) / feet.length;
}

for (const { id: skin, horns } of SKINS) {
  const sheet = readPng(join(skinsFolder, skin, "body.png"));
  const front = describe(cropFrame(sheet, 0, 0));
  const back = describe(cropFrame(sheet, 0, 2));
  const spin = { width: FRAME * SPIN_FRAMES, height: FRAME, data: Buffer.alloc(FRAME * SPIN_FRAMES * FRAME * 4) };
  for (let frame = 0; frame < SPIN_FRAMES; frame++) {
    const pixels = turnFrame(front, back, Math.PI * 2 * frame / SPIN_FRAMES, horns);
    for (let y = 0; y < FRAME; y++) {
      pixels.copy(spin.data, (y * spin.width + frame * FRAME) * 4, y * FRAME * 4, (y + 1) * FRAME * 4);
    }
  }
  writePng(join(skinsFolder, skin, "spin.png"), spin);
  console.log(skin);
}
