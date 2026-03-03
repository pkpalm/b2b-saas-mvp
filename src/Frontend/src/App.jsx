import { useState, useRef } from "react";
import axios from "axios";

function App() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [token, setToken] = useState(null);
  const [messages, setMessages] = useState([]);
  const [input, setInput] = useState("");
  const socketRef = useRef(null);

  const login = async () => {
    try {
      const res = await axios.post("http://localhost:5000/login", {
        email,
        password,
      });

      const jwt = res.data.token;
      setToken(jwt);

      connectWebSocket(jwt);
    } catch (err) {
      alert("Login failed");
    }
  };

  const connectWebSocket = (jwt) => {
    const socket = new WebSocket(
      `ws://localhost:8081/ws?token=${jwt}`
    );

    socket.onmessage = (event) => {
      setMessages((prev) => [...prev, event.data]);
    };

    socketRef.current = socket;
  };

  const sendMessage = () => {
    if (socketRef.current && input) {
      socketRef.current.send(input);
      setInput("");
    }
  };

  if (!token) {
    return (
      <div style={{ padding: 20 }}>
        <h2>Login</h2>
        <input
          placeholder="Email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
        />
        <br />
        <input
          type="password"
          placeholder="Password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        <br />
        <button onClick={login}>Login</button>
      </div>
    );
  }

  return (
    <div style={{ padding: 20 }}>
      <h2>Chat</h2>

      <div
        style={{
          border: "1px solid black",
          height: 300,
          overflowY: "scroll",
          marginBottom: 10,
          padding: 10,
        }}
      >
        {messages.map((msg, index) => (
          <div key={index}>{msg}</div>
        ))}
      </div>

      <input
        value={input}
        onChange={(e) => setInput(e.target.value)}
        placeholder="Type message..."
      />
      <button onClick={sendMessage}>Send</button>
    </div>
  );
}

export default App;