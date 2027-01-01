package rokatnoise

import (
	"encoding/binary"
	"io"
	"net"
	"sync"
	"time"
)

// Conn is a framed, full-duplex channel over a connected socket.
// Socket deadlines and addresses are delegated to the underlying connection.
type Conn struct {
	net.Conn
	channel           *Channel
	readMu, writeMu   sync.Mutex
	closeOnce         sync.Once
	readFrame         [2 + MaxCiphertext]byte
	writeFrame        [2 + MaxCiphertext]byte
	remaining         []byte
	readErr, writeErr error
}

func writeAll(w io.Writer, b []byte) error {
	for len(b) > 0 {
		n, err := w.Write(b)
		if err != nil {
			return err
		}
		if n <= 0 {
			return io.ErrShortWrite
		}
		b = b[n:]
	}
	return nil
}

func readFrame(r io.Reader, frame []byte, min, max int) ([]byte, error) {
	if _, err := io.ReadFull(r, frame[:2]); err != nil {
		if err == io.EOF {
			return nil, io.ErrUnexpectedEOF
		}
		return nil, err
	}
	n := int(binary.BigEndian.Uint16(frame[:2]))
	if n < min || n > max {
		return nil, ErrProtocol
	}
	payload := frame[2 : 2+n]
	if _, err := io.ReadFull(r, payload); err != nil {
		if err == io.EOF {
			return nil, io.ErrUnexpectedEOF
		}
		return nil, err
	}
	return payload, nil
}

func startNoise(raw net.Conn) (*Conn, error) {
	state, hello, err := Initiate()
	if err != nil {
		return nil, err
	}
	var frame [2 + ReplySize]byte
	binary.BigEndian.PutUint16(frame[:2], HelloSize)
	copy(frame[2:], hello)
	if err = writeAll(raw, frame[:2+HelloSize]); err != nil {
		return nil, err
	}
	reply, err := readFrame(raw, frame[:], ReplySize, ReplySize)
	if err != nil {
		return nil, err
	}
	ch, err := state.Finish(reply)
	if err != nil {
		return nil, err
	}
	return &Conn{Conn: raw, channel: ch}, nil
}

func (c *Conn) Read(dst []byte) (int, error) {
	c.readMu.Lock()
	defer c.readMu.Unlock()
	if c.readErr != nil {
		return 0, c.readErr
	}
	if len(dst) == 0 {
		return 0, nil
	}
	if len(c.remaining) == 0 {
		var data []byte
		data, c.readErr = readFrame(c.Conn, c.readFrame[:], TagSize, MaxCiphertext)
		if c.readErr == nil {
			c.remaining, c.readErr = c.channel.Open(data[:0], data)
		}
		if c.readErr != nil {
			_ = c.Conn.Close()
			return 0, c.readErr
		}
		if len(c.remaining) == 0 {
			c.readErr = io.EOF
			return 0, io.EOF
		}
	}
	n := copy(dst, c.remaining)
	clear(c.remaining[:n])
	c.remaining = c.remaining[n:]
	return n, nil
}

func (c *Conn) Write(src []byte) (int, error) {
	c.writeMu.Lock()
	defer c.writeMu.Unlock()
	if c.writeErr != nil {
		return 0, c.writeErr
	}
	written := 0
	for len(src) > 0 {
		n := min(len(src), MaxPlaintext)
		if c.writeErr = c.writeRecord(src[:n]); c.writeErr != nil {
			_ = c.Conn.Close()
			return written, c.writeErr
		}
		src = src[n:]
		written += n
	}
	return written, nil
}

func (c *Conn) writeRecord(src []byte) error {
	b, err := c.channel.Seal(c.writeFrame[2:2], src)
	if err != nil {
		return err
	}
	binary.BigEndian.PutUint16(c.writeFrame[:2], uint16(len(b)))
	return writeAll(c.Conn, c.writeFrame[:2+len(b)])
}

func (c *Conn) Close() error {
	var err error
	c.closeOnce.Do(func() {
		// A blocked application write cannot prevent cancellation or disposal.
		_ = c.Conn.SetWriteDeadline(time.Now().Add(250 * time.Millisecond))
		if c.writeMu.TryLock() {
			if c.writeErr == nil {
				_ = c.writeRecord(nil)
			}
			c.writeErr = net.ErrClosed
			c.writeMu.Unlock()
		}
		err = c.Conn.Close()
	})
	return err
}
