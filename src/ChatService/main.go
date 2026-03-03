package main

import (
	"context"
	"log"
	"net/http"
	"time"

	"github.com/golang-jwt/jwt/v5"
	"github.com/google/uuid"
	"github.com/gorilla/websocket"
	"github.com/jackc/pgx/v5"
)

var upgrader = websocket.Upgrader{
	CheckOrigin: func(r *http.Request) bool {
		return true
	},
}

var db *pgx.Conn

var rooms = make(map[string][]*websocket.Conn)

func handleConnections(w http.ResponseWriter, r *http.Request) {

	// 1️⃣ Get JWT from query string
	tokenString := r.URL.Query().Get("token")
	if tokenString == "" {
		http.Error(w, "Missing token", http.StatusUnauthorized)
		return
	}

	// 2️⃣ Validate JWT (must match your .NET secret)
	token, err := jwt.Parse(tokenString, func(token *jwt.Token) (interface{}, error) {
		return []byte("DEV_SECRET_KEY"), nil
	})

	if err != nil || !token.Valid {
		http.Error(w, "Invalid token", http.StatusUnauthorized)
		return
	}

	claims, ok := token.Claims.(jwt.MapClaims)
	if !ok {
		http.Error(w, "Invalid claims", http.StatusUnauthorized)
		return
	}

	userId := claims["sub"].(string)
	companyId := claims["companyId"].(string)

	log.Println("User connected:", userId)
	log.Println("Company:", companyId)

	// 3️⃣ Upgrade to WebSocket AFTER auth
	conn, err := upgrader.Upgrade(w, r, nil)
	if err != nil {
		log.Println(err)
		return
	}

	defer conn.Close()

	// 4️⃣ Add connection to tenant room
	rooms[companyId] = append(rooms[companyId], conn)

	// 5️⃣ Listen for messages
	for {
		_, msg, err := conn.ReadMessage()
		if err != nil {
			log.Println("Disconnected:", userId)
			break
		}

		log.Println("Received from", userId, ":", string(msg))

		_, err = db.Exec(context.Background(),
			`INSERT INTO chat_messages (id, company_id, sender_id, content, created_at)
			VALUES ($1, $2, $3, $4, $5)`,
			uuid.New(),
			companyId,
			userId,
			string(msg),
			time.Now(),
		)

		if err != nil {
			log.Println("DB insert failed:", err)
		}

		// 6️⃣ Broadcast only to same tenant
		for _, client := range rooms[companyId] {
			err = client.WriteMessage(websocket.TextMessage, msg)
			if err != nil {
				log.Println(err)
				break
			}
		}
	}
}

func main() {
	conn, err := pgx.Connect(context.Background(),
		"postgres://postgres:yourpassword@localhost:5432/saasdb")

	if err != nil {
		log.Fatal("DB connection failed:", err)
	}

	db = conn
	http.HandleFunc("/ws", handleConnections)

	log.Println("Chat service running on :8081")
	log.Fatal(http.ListenAndServe(":8081", nil))
}
