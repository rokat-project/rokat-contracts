// Package rokatnoise implements the Rokat v1 NX channel shared by the
// signaling bridge and the standalone .NET transport. It owns no credentials,
// address policy, socket deadlines or application authorization.
package rokatnoise

import (
	"crypto/ecdh"
	"errors"
	"io"
	"sync"

	"github.com/flynn/noise"
)

const (
	HelloSize     = 32
	ReplySize     = 96
	ContextSize   = 64
	MaxPlaintext  = 16384
	TagSize       = 16
	MaxCiphertext = MaxPlaintext + TagSize
)

var (
	ErrProtocol = errors.New("invalid Rokat secure channel")
	ErrIdentity = errors.New("Rokat server identity mismatch")
	suite       = noise.NewCipherSuite(noise.DH25519, noise.CipherChaChaPoly, noise.HashBLAKE2s)
)

func config() noise.Config {
	return noise.Config{CipherSuite: suite, Pattern: noise.HandshakeNX, Prologue: []byte("Rokat/1")}
}

// Pending is one initiator handshake. Complete it exactly once.
type Pending struct {
	mu sync.Mutex
	hs *noise.HandshakeState
}

// Channel has independent send and receive counters. Each direction is
// terminal after a failed operation or authenticated end-of-stream.
type Channel struct {
	tx, rx  direction
	binding [ContextSize]byte
}

type direction struct {
	mu    sync.Mutex
	state *noise.CipherState
}

func initiate(random io.Reader) (*Pending, []byte, error) {
	cfg := config()
	cfg.Initiator, cfg.Random = true, random
	hs, err := noise.NewHandshakeState(cfg)
	if err != nil {
		return nil, nil, err
	}
	hello, _, _, err := hs.WriteMessage(nil, nil)
	if err != nil || len(hello) != HelloSize {
		return nil, nil, ErrProtocol
	}
	return &Pending{hs: hs}, hello, nil
}

func (p *Pending) Finish(reply []byte) (*Channel, error) {
	p.mu.Lock()
	defer p.mu.Unlock()
	hs := p.hs
	p.hs = nil
	if hs == nil || len(reply) != ReplySize {
		return nil, ErrProtocol
	}
	payload, send, receive, err := hs.ReadMessage(nil, reply)
	if err != nil || len(payload) != 0 {
		return nil, ErrProtocol
	}
	return channel(hs, hs.PeerStatic(), send, receive)
}

func accept(private, hello []byte, random io.Reader) (*Channel, []byte, error) {
	if len(private) != 32 || len(hello) != HelloSize {
		return nil, nil, ErrProtocol
	}
	key, err := ecdh.X25519().NewPrivateKey(private)
	if err != nil {
		return nil, nil, ErrProtocol
	}
	cfg := config()
	cfg.StaticKeypair = noise.DHKey{Private: key.Bytes(), Public: key.PublicKey().Bytes()}
	defer clear(cfg.StaticKeypair.Private)
	cfg.Random = random
	hs, err := noise.NewHandshakeState(cfg)
	if err != nil {
		return nil, nil, err
	}
	payload, _, _, err := hs.ReadMessage(nil, hello)
	if err != nil || len(payload) != 0 {
		return nil, nil, ErrProtocol
	}
	reply, receive, send, err := hs.WriteMessage(nil, nil)
	if err != nil || len(reply) != ReplySize {
		return nil, nil, ErrProtocol
	}
	ch, err := channel(hs, cfg.StaticKeypair.Public, send, receive)
	return ch, reply, err
}

func channel(hs *noise.HandshakeState, responder []byte, send, receive *noise.CipherState) (*Channel, error) {
	if send == nil || receive == nil || len(hs.ChannelBinding()) != 32 || len(responder) != 32 {
		return nil, ErrProtocol
	}
	ch := &Channel{}
	ch.tx.state, ch.rx.state = send, receive
	copy(ch.binding[:32], hs.ChannelBinding())
	copy(ch.binding[32:], responder)
	return ch, nil
}

func (c *Channel) Binding() [ContextSize]byte { return c.binding }

func (c *Channel) Seal(out, data []byte) ([]byte, error) {
	d := &c.tx
	d.mu.Lock()
	defer d.mu.Unlock()
	if d.state == nil || len(data) > MaxPlaintext {
		d.state = nil
		return nil, ErrProtocol
	}
	b, err := d.state.Encrypt(out, nil, data)
	if err != nil || len(data) == 0 {
		d.state = nil
	}
	return b, err
}

func (c *Channel) Open(out, data []byte) ([]byte, error) {
	d := &c.rx
	d.mu.Lock()
	defer d.mu.Unlock()
	if d.state == nil || len(data) < TagSize || len(data) > MaxCiphertext {
		d.state = nil
		return nil, ErrProtocol
	}
	b, err := d.state.Decrypt(out, nil, data)
	if err != nil || len(data) == TagSize {
		d.state = nil
	}
	if err != nil {
		return nil, ErrProtocol
	}
	return b, nil
}
