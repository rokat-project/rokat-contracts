package rokatnoise

import (
	"bytes"
	"crypto/ecdsa"
	"crypto/elliptic"
	"crypto/rand"
	"crypto/sha256"
	"crypto/tls"
	"crypto/x509"
	"encoding/base64"
	"encoding/binary"
	"encoding/hex"
	"io"
	"math/big"
	"net"
	"net/url"
	"strings"
)

// OpenClient verifies the previously trusted Rokat identity before allowing
// signaling bytes on an already resolved and connected public socket. For
// HTTPS the caller supplies a verified TLS connection with HTTP/1.1 ALPN.
// The caller owns the handshake deadline. On failure the socket is closed.
func OpenClient(conn net.Conn, origin, instanceID, identityKey string) (net.Conn, error) {
	peer, err := open(conn, origin, instanceID, identityKey)
	if err != nil {
		_ = conn.Close()
	}
	return peer, err
}

func open(conn net.Conn, origin, instanceID, identityKey string) (net.Conn, error) {
	u, err := url.Parse(origin)
	if err != nil || u.Hostname() == "" || len(origin) > 512 || u.Scheme+"://"+u.Host != origin ||
		strings.ContainsAny(origin, "\r\n\t ") {
		return nil, ErrProtocol
	}
	id, err := hex.DecodeString(strings.ReplaceAll(instanceID, "-", ""))
	if err != nil || len(id) != 16 || bytes.Equal(id, make([]byte, 16)) {
		return nil, ErrIdentity
	}
	spki, err := base64.StdEncoding.Strict().DecodeString(identityKey)
	if err != nil || len(spki) != 91 {
		return nil, ErrIdentity
	}
	parsed, err := x509.ParsePKIXPublicKey(spki)
	if err != nil {
		return nil, ErrIdentity
	}
	public, ok := parsed.(*ecdsa.PublicKey)
	if !ok || public.Curve != elliptic.P256() {
		return nil, ErrIdentity
	}
	var binding [ContextSize]byte
	switch u.Scheme {
	case "http":
		ch, err := startNoise(conn)
		if err != nil {
			return nil, err
		}
		binding, conn = ch.channel.Binding(), ch
	case "https":
		peer, ok := conn.(interface{ ConnectionState() tls.ConnectionState })
		if !ok {
			return nil, ErrProtocol
		}
		state := peer.ConnectionState()
		if !state.HandshakeComplete || len(state.VerifiedChains) == 0 ||
			state.VerifiedChains[0][0].VerifyHostname(u.Hostname()) != nil ||
			(state.NegotiatedProtocol != "" && state.NegotiatedProtocol != "http/1.1") {
			return nil, ErrProtocol
		}
		if err = upgrade(conn, u.Host); err != nil {
			return nil, err
		}
	default:
		return nil, ErrProtocol
	}
	request := make([]byte, 38+len(origin))
	copy(request, "RKT1")
	rand.Read(request[4:36])
	binary.BigEndian.PutUint16(request[36:38], uint16(len(origin)))
	copy(request[38:], origin)
	if err = writeAll(conn, request); err != nil {
		return nil, err
	}
	var response [175]byte
	if _, err = io.ReadFull(conn, response[:]); err != nil {
		return nil, err
	}
	if string(response[:4]) != "RKT1" || !bytes.Equal(response[4:20], id) ||
		!bytes.Equal(response[20:111], spki) {
		return nil, ErrIdentity
	}
	hash := sha256.New()
	hash.Write(request)
	hash.Write(response[:111])
	hash.Write(binding[:])
	if !ecdsa.Verify(public, hash.Sum(nil), new(big.Int).SetBytes(response[111:143]),
		new(big.Int).SetBytes(response[143:])) {
		return nil, ErrIdentity
	}
	return conn, nil
}

func upgrade(conn net.Conn, authority string) error {
	request := "GET /.well-known/rokat-transport HTTP/1.1\r\nHost: " + authority +
		"\r\nConnection: Upgrade\r\nUpgrade: rokat/1\r\n\r\n"
	if err := writeAll(conn, []byte(request)); err != nil {
		return err
	}
	// No application bytes can arrive until the client sends its challenge.
	var header [8192]byte
	for pos := 0; pos < len(header); {
		n, err := conn.Read(header[pos:])
		pos += n
		if err != nil {
			return err
		}
		if !bytes.HasSuffix(header[:pos], []byte("\r\n\r\n")) {
			continue
		}
		lines := strings.Split(string(header[:pos-4]), "\r\n")
		if !strings.HasPrefix(lines[0], "HTTP/1.1 101 ") {
			return ErrProtocol
		}
		connection, upgrade := false, false
		for _, line := range lines[1:] {
			k, v, ok := strings.Cut(line, ":")
			if !ok {
				return ErrProtocol
			}
			switch strings.ToLower(k) {
			case "connection":
				connection = strings.EqualFold(strings.TrimSpace(v), "Upgrade")
			case "upgrade":
				upgrade = strings.EqualFold(strings.TrimSpace(v), "rokat/1")
			}
		}
		if connection && upgrade {
			return nil
		}
		return ErrProtocol
	}
	return ErrProtocol
}
