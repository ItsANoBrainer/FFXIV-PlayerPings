import express from 'express';
import { createServer } from 'http';
import { Server } from 'socket.io';
import config from './config/config.js';

const HEARTBEAT_INTERVAL = 30_000;
const HEARTBEAT_TIMEOUT = 10_000;

const app = express();
const httpServer = createServer(app);
const io = new Server(httpServer);

app.get('/', (_req, res) => {
    res.send('PlayerPings Server');
});

// create a testing post waypoint for sending ping data to the websocket server clients
app.post('/ping', express.json(), (req, res) => {
	const pingData = req.body;

	console.log('Received ping data via HTTP POST:', pingData);
	io.emit('pingReceive', JSON.stringify(pingData));
	res.status(200).send('Ping data received and broadcasted to WebSocket clients');
});

app.get('/rooms', express.json(), (req, res) => {
	const rooms = {};
	for (const [roomName, room] of io.sockets.adapter.rooms) {
		// Only include rooms that are not individual socket rooms
		if (!io.sockets.sockets.has(roomName)) {
			rooms[roomName] = Array.from(room);
		}
	}
	res.status(200).json(rooms);
})

app.get('/sockets', express.json(), (req, res) => {
	const sockets = {};
	for (const [socketId, socket] of io.sockets.sockets) {
		sockets[socketId] = {
			identifier: socket.data.identifier,
			rooms: Array.from(socket.rooms).filter(r => r !== socketId) // Exclude the socket's own room
		};
	}
	res.status(200).json(sockets);
})

app.post('/beep', express.json(), (req, res) => {
	io.emit('pingReceive', { "example": "beep" });
	res.status(200).send('Beep data broadcasted to WebSocket clients');
});

function joinRoom(socket, roomName) {
	socket.join(roomName);
	console.log(`Client ${socket.data.identifier} joined room: ${roomName}`);
}

function leaveRoom(socket) {
	if (!socket?.rooms.size > 1) {
		console.log(`Client ${socket.data.identifier} is not in a room.`);
		return;
	}

	const roomName = [...socket.rooms].find(r => r !== socket.id);
	if (!roomName) {
		console.log(`Client ${socket.data.identifier} is not in a room to leave.`);
	}

	socket.leave(roomName);
	console.log(`Client ${socket.data.identifier} left room: ${roomName}`);
}

io.on('connection', async (socket) => {
	const identifier = socket.handshake.auth.identifier;
    console.log(`Client connected: ${identifier}`);
	socket.data.identifier = identifier;
	socket.data.lastPong = Date.now();

	socket.on('heartbeatPong', () => {
		socket.data.lastPong = Date.now();
	});

	// Search through all sockets for any that have the same identifier and disconnect this socket if a match is found
	// for (const [id, s] of io.sockets.sockets) {
	// 	if (s.data.identifier === identifier && s.id !== socket.id) {
	// 		console.log(`Duplicate identifier found for ${identifier}. Disconnecting socket ${socket.id}`);
	// 		socket.emit('message', { action: 'connectionFailed', type: "message", message: 'A client with this identifier is already connected. Disconnecting.' });
	// 		socket.disconnect();
	// 		return;
	// 	}
	// }

	// // wait 100ms
	await new Promise(resolve => setTimeout(resolve, 1000));
	socket.emit('connectionSuccess', JSON.stringify({ message: 'Successfully connected to PlayerPings Server' }));

	socket.on('pingServer', async (data) => {
		console.log(`Received pingSend from ${socket.data.identifier}:`, JSON.parse(data));
		socket.broadcast.emit('pingClient', data);
	});

	socket.on('joinRoom', async (data) => {
		data = JSON.parse(data);
		console.log(`Received joinRoom from ${socket.data.identifier}:`, data);

		let { roomType, roomId, forceLeaveRoom } = data;
		if (roomType !== "public" || roomType !== "private") {
			console.log(`Client ${socket.data.identifier} sent joinRoom with invalid roomType. Data:`, data);
			socket.emit('message', { action: 'joinRoomFailed', type: "message", message: 'Invalid roomType provided. Must be "public" or "private".' });
			return;
		}
		if (!roomId) {
			console.log(`Client ${socket.data.identifier} sent joinRoom with no roomId. Data:`, data);
			socket.emit('message', { action: 'joinRoomFailed', type: "message", message: 'No roomId provided.' });
			return;
		}

		roomId = `${roomType}:${roomId}`;

		if (forceLeaveRoom) {
			const currentRoom = [...socket.rooms].find(r => r !== socket.id);
			if (currentRoom) leaveRoom(socket, currentRoom);
		} else if (socket?.rooms.size > 1) {
			console.log(`Client ${socket.data.identifier} is already in a room. Cannot join another room without leaving the current one.`);
			socket.emit('message', { action: 'joinRoomFailed', type: "message", message: 'You are already in a room. Please leave the current room before joining another one.' });
			return;
		}

		joinRoom(socket, roomId);
	})

    socket.on('disconnect', () => {
        console.log(`Client disconnected: ${socket.data.identifier}`);
    });
});

setInterval(() => {
	const now = Date.now();
	for (const socket of io.sockets.sockets.values()) {
		if (now - socket.data.lastPong > HEARTBEAT_INTERVAL + HEARTBEAT_TIMEOUT) {
			console.log(`Heartbeat timeout for ${socket.data.identifier}. Disconnecting.`);
			socket.disconnect(true);
		} else {
			socket.emit('heartbeatPing');
		}
	}
}, HEARTBEAT_INTERVAL);

httpServer.listen(config.PORT, () => {
    console.log(`Server listening on port ${config.PORT}`);
});
