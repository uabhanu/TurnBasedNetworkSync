import { DurableObject } from "cloudflare:workers";

const ROOM_CODE_REGEX = /^[ABCDEFGHJKLMNPQRSTUVWXYZ23456789]{6}$/;
const CONTROL_SENDER_ID = 0;
const PROTOCOL_VERSION = 1;
const MIN_PLAYERS = 2;
const MAX_PLAYERS = 4;

const MSG_JOIN_ROOM = 1;
const MSG_SEAT_ROSTER = 2;
const MSG_SET_READY = 3;
const MSG_MATCH_HANDSHAKE = 4;
const MSG_ROOM_ERROR = 5;
const MSG_REJOIN_SEAT = 6;
const MSG_REJOIN_ACK = 7;
const MSG_SET_DISPLAY_NAME = 8;
const MSG_SEAT_PROFILES = 9;

const PHASE_WAITING = 2;
const PHASE_IN_MATCH = 4;

const ERR_ROOM_FULL = 1;
const ERR_MATCH_ALREADY_STARTED = 2;
const ERR_PROTOCOL_MISMATCH = 4;
const ERR_NOT_HOST = 5;
const ERR_INSUFFICIENT_PLAYERS = 6;
const ERR_SEAT_UNAVAILABLE = 8;

const JOIN_FRAME_SIZE = 4;
const REJOIN_SEAT_FRAME_SIZE = 4;
const SET_READY_FRAME_SIZE = 3;
const SET_DISPLAY_NAME_HEADER_SIZE = 3;
const MAX_DISPLAY_NAME_CHARS = 16;
const MAX_DISPLAY_NAME_BYTES = 24;
const HANDSHAKE_FRAME_SIZE = 14;
const HANDSHAKE_PLAYER_COUNT_OFFSET = 6;
const HANDSHAKE_ASSIGNED_PEER_OFFSET = 7;
const HANDSHAKE_AI_SEAT_MASK_OFFSET = 13;

const RELAY_HEADER_SIZE = 3;
const BROADCAST_TARGET_ID = 0;
const EMPTY_MATCH_GRACE_MS = 300000;

const textEncoder = new TextEncoder();
const textDecoder = new TextDecoder();

const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type"
};

function sanitiseDisplayName(raw) {
  if (typeof raw !== "string") {
    return "";
  }

  let cleaned = raw
    .replace(/[\u0000-\u001F\u007F-\u009F]/g, "")
    .replace(/\s+/g, " ")
    .trim();

  if (cleaned.length > MAX_DISPLAY_NAME_CHARS) {
    cleaned = cleaned.slice(0, MAX_DISPLAY_NAME_CHARS).trim();
  }

  while (cleaned.length > 0 && textEncoder.encode(cleaned).length > MAX_DISPLAY_NAME_BYTES) {
    cleaned = cleaned.slice(0, -1).trim();
  }

  return cleaned;
}

export default {
  async fetch(request, env) {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const url = new URL(request.url);
    if (url.pathname === "/health") {
      return new Response(JSON.stringify({ status: "ok" }), {
        status: 200,
        headers: { ...CORS_HEADERS, "Content-Type": "application/json" }
      });
    }

    const match = url.pathname.match(/^\/room\/([A-Za-z0-9-]+)$/);
    if (!match) {
      return new Response("Not Found", { status: 404, headers: CORS_HEADERS });
    }

    const roomCode = match[1].toUpperCase().replace(/-/g, "");
    if (!ROOM_CODE_REGEX.test(roomCode)) {
      return new Response("Invalid Room Code", { status: 400, headers: CORS_HEADERS });
    }

    if (request.headers.get("Upgrade") !== "websocket") {
      return new Response("Expected WebSocket Upgrade", { status: 426, headers: CORS_HEADERS });
    }

    const id = env.PROXIMITY_ROOMS.idFromName(roomCode);
    const stub = env.PROXIMITY_ROOMS.get(id);
    return stub.fetch(request);
  }
};

export class ProximityRoomDurableObject extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.ctx = ctx;
  }

  async fetch(request) {
    if (request.headers.get("Upgrade") !== "websocket") {
      return new Response("Expected WebSocket", { status: 426 });
    }

    const pair = new WebSocketPair();
    const [client, server] = Object.values(pair);
    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ seatId: 0, ready: false, displayName: "" });
    return new Response(null, { status: 101, webSocket: client });
  }

  async alarm() {
    const seated = this.getSeatSockets();
    if (seated.size === 0) {
      await this.ctx.storage.delete("meta");
    }
  }

  async webSocketMessage(ws, message) {
    if (!(message instanceof ArrayBuffer)) {
      return;
    }

    const bytes = new Uint8Array(message);
    if (bytes.length === 0) {
      return;
    }

    if (bytes[0] === CONTROL_SENDER_ID) {
      await this.handleControlFrame(ws, bytes);
      return;
    }

    this.handleRelayGameFrame(ws, bytes);
  }

  async webSocketClose(ws) {
    await this.handleDisconnect(ws);
  }

  async webSocketError(ws) {
    await this.handleDisconnect(ws);
  }

  async getRoomMeta() {
    const stored = await this.ctx.storage.get("meta");
    if (stored) {
      return stored;
    }

    return { maxPlayers: MAX_PLAYERS, hostPeerId: 0, phase: PHASE_WAITING, aiSeatMask: 0 };
  }

  async saveRoomMeta(meta) {
    await this.ctx.storage.put("meta", meta);
  }

  getSeatSockets() {
    const seated = new Map();
    for (const sock of this.ctx.getWebSockets()) {
      const att = sock.deserializeAttachment();
      if (att && att.seatId >= 1 && att.seatId <= MAX_PLAYERS) {
        seated.set(att.seatId, { sock, att });
      }
    }

    return seated;
  }

  sendError(ws, errorCode) {
    ws.send(new Uint8Array([CONTROL_SENDER_ID, MSG_ROOM_ERROR, errorCode]));
  }

  broadcastSeatProfiles() {
    const seated = this.getSeatSockets();
    if (seated.size === 0) {
      return;
    }

    const encodedNames = [];
    let totalBytes = 2;

    for (let seat = 1; seat <= MAX_PLAYERS; seat++) {
      const entry = seated.get(seat);
      const cleanName = entry ? sanitiseDisplayName(entry.att.displayName || "") : "";
      const utf8 = cleanName.length > 0 ? textEncoder.encode(cleanName) : new Uint8Array(0);
      encodedNames.push(utf8);
      totalBytes += 1 + utf8.length;
    }

    const frame = new Uint8Array(totalBytes);
    frame[0] = CONTROL_SENDER_ID;
    frame[1] = MSG_SEAT_PROFILES;

    let offset = 2;
    for (const utf8 of encodedNames) {
      frame[offset++] = utf8.length;
      if (utf8.length > 0) {
        frame.set(utf8, offset);
        offset += utf8.length;
      }
    }

    for (const entry of seated.values()) {
      entry.sock.send(frame);
    }
  }

  broadcastRoster(meta) {
    const seated = this.getSeatSockets();
    let occupiedMask = 0;
    let readyMask = 0;

    for (const [seatId, entry] of seated.entries()) {
      const bit = 1 << (seatId - 1);
      occupiedMask |= bit;
      if (entry.att.ready) {
        readyMask |= bit;
      }
    }

    for (const [seatId, entry] of seated.entries()) {
      entry.sock.send(
        new Uint8Array([
          CONTROL_SENDER_ID,
          MSG_SEAT_ROSTER,
          seatId,
          meta.hostPeerId,
          meta.maxPlayers,
          occupiedMask,
          readyMask,
          meta.phase
        ])
      );
    }

    this.broadcastSeatProfiles();
  }

  async handleControlFrame(ws, bytes) {
    if (bytes.length < 2) {
      return;
    }

    const msgType = bytes[1];
    const meta = await this.getRoomMeta();
    const att = ws.deserializeAttachment() || { seatId: 0, ready: false, displayName: "" };

    if (msgType === MSG_JOIN_ROOM) {
      if (bytes.length < JOIN_FRAME_SIZE) {
        return;
      }

      const requestedPlayers = bytes[2];
      const protocolVersion = bytes[3];
      if (protocolVersion !== PROTOCOL_VERSION) {
        this.sendError(ws, ERR_PROTOCOL_MISMATCH);
        return;
      }

      if (meta.phase === PHASE_IN_MATCH) {
        this.sendError(ws, ERR_MATCH_ALREADY_STARTED);
        return;
      }

      if (att.seatId >= 1 && att.seatId <= MAX_PLAYERS) {
        this.broadcastRoster(meta);
        return;
      }

      const seated = this.getSeatSockets();
      if (seated.size === 0) {
        meta.maxPlayers = Math.min(MAX_PLAYERS, Math.max(MIN_PLAYERS, requestedPlayers));
        meta.phase = PHASE_WAITING;
        meta.aiSeatMask = 0;
      }

      let assignedSeat = 0;
      for (let seat = 1; seat <= meta.maxPlayers; seat++) {
        if (!seated.has(seat)) {
          assignedSeat = seat;
          break;
        }
      }

      if (assignedSeat === 0) {
        this.sendError(ws, ERR_ROOM_FULL);
        return;
      }

      if (meta.hostPeerId === 0 || !seated.has(meta.hostPeerId)) {
        meta.hostPeerId = assignedSeat;
      }

      ws.serializeAttachment({ seatId: assignedSeat, ready: false, displayName: att.displayName || "" });
      await this.ctx.storage.deleteAlarm();
      await this.saveRoomMeta(meta);
      this.broadcastRoster(meta);
      return;
    }

    if (msgType === MSG_SET_DISPLAY_NAME) {
      if (bytes.length < SET_DISPLAY_NAME_HEADER_SIZE) {
        return;
      }

      const byteLength = bytes[2];
      if (byteLength > MAX_DISPLAY_NAME_BYTES || bytes.length < SET_DISPLAY_NAME_HEADER_SIZE + byteLength) {
        return;
      }

      const rawName = byteLength > 0
        ? textDecoder.decode(bytes.subarray(SET_DISPLAY_NAME_HEADER_SIZE, SET_DISPLAY_NAME_HEADER_SIZE + byteLength))
        : "";
      att.displayName = sanitiseDisplayName(rawName);
      ws.serializeAttachment(att);

      if (att.seatId >= 1 && att.seatId <= MAX_PLAYERS && meta.phase === PHASE_WAITING) {
        this.broadcastSeatProfiles();
      }
      return;
    }

    if (msgType === MSG_REJOIN_SEAT) {
      if (bytes.length < REJOIN_SEAT_FRAME_SIZE) {
        return;
      }

      const requestedSeat = bytes[2];
      const protocolVersion = bytes[3];
      if (protocolVersion !== PROTOCOL_VERSION) {
        this.sendError(ws, ERR_PROTOCOL_MISMATCH);
        return;
      }

      const seatBit = 1 << (requestedSeat - 1);
      if (meta.phase !== PHASE_IN_MATCH || requestedSeat < 1 || requestedSeat > meta.maxPlayers || ((meta.aiSeatMask || 0) & seatBit) !== 0) {
        this.sendError(ws, ERR_SEAT_UNAVAILABLE);
        return;
      }

      const seated = this.getSeatSockets();
      const existing = seated.get(requestedSeat);
      if (existing && existing.sock !== ws) {
        this.sendError(ws, ERR_SEAT_UNAVAILABLE);
        return;
      }

      ws.serializeAttachment({ seatId: requestedSeat, ready: true, displayName: att.displayName || "" });
      await this.ctx.storage.deleteAlarm();
      ws.send(
        new Uint8Array([
          CONTROL_SENDER_ID,
          MSG_REJOIN_ACK,
          requestedSeat,
          meta.hostPeerId,
          meta.maxPlayers,
          meta.phase
        ])
      );
      return;
    }

    if (msgType === MSG_SET_READY) {
      if (bytes.length < SET_READY_FRAME_SIZE || att.seatId === 0 || meta.phase !== PHASE_WAITING) {
        return;
      }

      att.ready = bytes[2] !== 0;
      ws.serializeAttachment(att);
      this.broadcastRoster(meta);
      return;
    }

    if (msgType === MSG_MATCH_HANDSHAKE) {
      if (bytes.length < HANDSHAKE_FRAME_SIZE || att.seatId === 0) {
        return;
      }

      if (att.seatId !== meta.hostPeerId) {
        this.sendError(ws, ERR_NOT_HOST);
        return;
      }

      const playerCount = bytes[HANDSHAKE_PLAYER_COUNT_OFFSET];
      const aiSeatMask = bytes[HANDSHAKE_AI_SEAT_MASK_OFFSET];
      if (playerCount < MIN_PLAYERS || playerCount > meta.maxPlayers) {
        this.sendError(ws, ERR_SEAT_UNAVAILABLE);
        return;
      }

      const validSeatsMask = (1 << playerCount) - 1;
      const seated = this.getSeatSockets();
      let occupiedMask = 0;
      for (const seatId of seated.keys()) {
        occupiedMask |= 1 << (seatId - 1);
      }

      if ((aiSeatMask & ~validSeatsMask) !== 0 || (aiSeatMask & occupiedMask) !== 0) {
        this.sendError(ws, ERR_SEAT_UNAVAILABLE);
        return;
      }

      let aiCount = 0;
      for (let seat = 1; seat <= playerCount; seat++) {
        if ((aiSeatMask & (1 << (seat - 1))) !== 0) {
          aiCount++;
        }
      }

      if (seated.size + aiCount < MIN_PLAYERS) {
        this.sendError(ws, ERR_INSUFFICIENT_PLAYERS);
        return;
      }

      meta.phase = PHASE_IN_MATCH;
      meta.aiSeatMask = aiSeatMask;
      await this.saveRoomMeta(meta);

      for (const [seatId, entry] of seated.entries()) {
        const personalised = new Uint8Array(bytes.subarray(0, HANDSHAKE_FRAME_SIZE));
        personalised[HANDSHAKE_ASSIGNED_PEER_OFFSET] = seatId;
        entry.sock.send(personalised);
      }
    }
  }

  handleRelayGameFrame(ws, bytes) {
    if (bytes.length <= RELAY_HEADER_SIZE) {
      return;
    }

    const att = ws.deserializeAttachment();
    if (!att || att.seatId < 1 || att.seatId > MAX_PLAYERS) {
      return;
    }

    const senderPeerId = bytes[0];
    const targetPeerId = bytes[1];
    if (senderPeerId !== att.seatId) {
      return;
    }

    const seated = this.getSeatSockets();
    if (targetPeerId === BROADCAST_TARGET_ID) {
      for (const [seatId, entry] of seated.entries()) {
        if (seatId !== senderPeerId) {
          entry.sock.send(bytes);
        }
      }
      return;
    }

    const target = seated.get(targetPeerId);
    if (target && targetPeerId !== senderPeerId) {
      target.sock.send(bytes);
    }
  }

  async handleDisconnect(ws) {
    const att = ws.deserializeAttachment();
    if (!att || att.seatId === 0) {
      return;
    }

    const disconnectedSeat = att.seatId;
    ws.serializeAttachment({ seatId: 0, ready: false, displayName: "" });

    const meta = await this.getRoomMeta();
    const seated = this.getSeatSockets();

    if (seated.size === 0) {
      if (meta.phase === PHASE_IN_MATCH) {
        await this.ctx.storage.setAlarm(Date.now() + EMPTY_MATCH_GRACE_MS);
      } else {
        await this.ctx.storage.delete("meta");
      }
      return;
    }

    if (meta.phase === PHASE_WAITING && meta.hostPeerId === disconnectedSeat) {
      let lowestSeat = MAX_PLAYERS + 1;
      for (const seatId of seated.keys()) {
        if (seatId < lowestSeat) {
          lowestSeat = seatId;
        }
      }

      meta.hostPeerId = lowestSeat <= MAX_PLAYERS ? lowestSeat : 0;
      await this.saveRoomMeta(meta);
    }

    if (meta.phase === PHASE_WAITING) {
      this.broadcastRoster(meta);
    }
  }
}