mergeInto(LibraryManager.library, {
  $ProximityWsState: {
    nextHandle: 1,
    sockets: {}
  },

  ProximityWs_Create__deps: ['$ProximityWsState'],
  ProximityWs_Create: function (maxMessageSize, maxQueueCount) {
    var handle = ProximityWsState.nextHandle++;
    ProximityWsState.sockets[handle] = {
      ws: null,
      state: 0,
      maxMessageSize: maxMessageSize,
      maxQueueCount: maxQueueCount,
      queue: []
    };
    return handle;
  },

  ProximityWs_Connect__deps: ['$ProximityWsState'],
  ProximityWs_Connect: function (handle, urlPtr) {
    var entry = ProximityWsState.sockets[handle];
    if (!entry) { return 0; }

    var url = UTF8ToString(urlPtr);
    if (!url || (url.indexOf('ws://') !== 0 && url.indexOf('wss://') !== 0)) { return 0; }

    if (entry.ws) {
      try { entry.ws.close(); } catch (e) { }
      entry.ws = null;
    }

    entry.queue.length = 0;
    entry.state = 1;

    try {
      var ws = new WebSocket(url);
      ws.binaryType = 'arraybuffer';

      ws.onopen = function () {
        if (entry.ws === ws) { entry.state = 2; }
      };

      ws.onmessage = function (evt) {
        if (entry.ws !== ws || !(evt.data instanceof ArrayBuffer)) { return; }
        var bytes = new Uint8Array(evt.data);
        if (bytes.length === 0 || bytes.length > entry.maxMessageSize) { return; }
        if (entry.queue.length < entry.maxQueueCount) {
          entry.queue.push(bytes);
        }
      };

      ws.onerror = function () {
        if (entry.ws === ws) { entry.state = 4; }
      };

      ws.onclose = function () {
        if (entry.ws === ws) {
          entry.ws = null;
          if (entry.state !== 4) { entry.state = 0; }
        }
      };

      entry.ws = ws;
      return 1;
    } catch (e) {
      entry.state = 4;
      return 0;
    }
  },

  ProximityWs_GetState__deps: ['$ProximityWsState'],
  ProximityWs_GetState: function (handle) {
    var entry = ProximityWsState.sockets[handle];
    return entry ? entry.state : 0;
  },

  ProximityWs_SendBinary__deps: ['$ProximityWsState'],
  ProximityWs_SendBinary: function (handle, dataPtr, length) {
    var entry = ProximityWsState.sockets[handle];
    if (!entry || !entry.ws || entry.state !== 2 || length <= 0 || length > entry.maxMessageSize) { return 0; }

    try {
      var payloadCopy = HEAPU8.slice(dataPtr, dataPtr + length);
      entry.ws.send(payloadCopy);
      return 1;
    } catch (e) {
      return 0;
    }
  },

  ProximityWs_DequeueBinary__deps: ['$ProximityWsState'],
  ProximityWs_DequeueBinary: function (handle, dstPtr, dstCapacity) {
    var entry = ProximityWsState.sockets[handle];
    if (!entry || entry.queue.length === 0) { return 0; }

    var msg = entry.queue.shift();
    if (msg.length > dstCapacity) { return -1; }

    HEAPU8.set(msg, dstPtr);
    return msg.length;
  },

  ProximityWs_Close__deps: ['$ProximityWsState'],
  ProximityWs_Close: function (handle) {
    var entry = ProximityWsState.sockets[handle];
    if (!entry) { return; }

    if (entry.ws) {
      var ws = entry.ws;
      entry.ws = null;
      entry.state = 3;
      try { ws.close(); } catch (e) { }
    }

    entry.queue.length = 0;
    entry.state = 0;
  },

  ProximityWs_Destroy__deps: ['$ProximityWsState'],
  ProximityWs_Destroy: function (handle) {
    var entry = ProximityWsState.sockets[handle];
    if (!entry) { return; }

    if (entry.ws) {
      try { entry.ws.close(); } catch (e) { }
      entry.ws = null;
    }

    delete ProximityWsState.sockets[handle];
  }
});