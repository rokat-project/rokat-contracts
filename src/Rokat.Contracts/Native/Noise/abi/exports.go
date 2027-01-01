// Package abi exposes the Noise C ABI. Callers own the flat buffers. No Go pointers or keys
// cross the ABI as handles, and no caller-owned pointer survives a call.
package abi

/*
#include <stdint.h>
*/
import "C"

import (
	"sync"
	"sync/atomic"
	"unsafe"

	rn "github.com/rokat-project/rokat-contracts/noise"
)

// A state lookup holds a Go reference for the complete operation, even
// when the owner cancels and releases its handle concurrently.
type state struct {
	pending *rn.Pending
	channel atomic.Pointer[rn.Channel]
}

var (
	handles sync.Map
	next    atomic.Uint64
)

func keep(s *state) C.uint64_t {
	h := next.Add(1)
	handles.Store(h, s)
	return C.uint64_t(h)
}

func find(h C.uint64_t) *state {
	s, _ := handles.Load(uint64(h))
	value, _ := s.(*state)
	return value
}

func bytes(p *C.uint8_t, n int) []byte {
	return unsafe.Slice((*byte)(unsafe.Pointer(p)), n)
}

//export rokat_noise_begin_v1
func rokat_noise_begin_v1(hello *C.uint8_t) C.uint64_t {
	if hello == nil {
		return 0
	}
	p, msg, err := rn.Initiate()
	if err != nil {
		return 0
	}
	copy(bytes(hello, rn.HelloSize), msg)
	return keep(&state{pending: p})
}

//export rokat_noise_finish_v1
func rokat_noise_finish_v1(h C.uint64_t, reply, binding *C.uint8_t) C.int {
	s := find(h)
	if s == nil || s.pending == nil || binding == nil || reply == nil {
		return -1
	}
	c, err := s.pending.Finish(bytes(reply, rn.ReplySize))
	if err != nil {
		return -1
	}
	b := c.Binding()
	copy(bytes(binding, rn.ContextSize), b[:])
	s.channel.Store(c)
	return 0
}

//export rokat_noise_accept_v1
func rokat_noise_accept_v1(privateKey, hello, reply, binding *C.uint8_t) C.uint64_t {
	if privateKey == nil || hello == nil || reply == nil || binding == nil {
		return 0
	}
	c, response, err := rn.Accept(bytes(privateKey, 32), bytes(hello, rn.HelloSize))
	if err != nil {
		return 0
	}
	b := c.Binding()
	copy(bytes(binding, rn.ContextSize), b[:])
	copy(bytes(reply, rn.ReplySize), response)
	s := &state{}
	s.channel.Store(c)
	return keep(s)
}

//export rokat_noise_seal_v1
func rokat_noise_seal_v1(h C.uint64_t, data *C.uint8_t, n C.int, dst *C.uint8_t, capacity C.int) C.int {
	s := find(h)
	if s == nil || s.channel.Load() == nil || dst == nil || (data == nil && n != 0) ||
		n < 0 || n > rn.MaxPlaintext || capacity < n+rn.TagSize {
		return -1
	}
	out, err := s.channel.Load().Seal(bytes(dst, int(n)+rn.TagSize)[:0], bytes(data, int(n)))
	if err != nil {
		return -1
	}
	return C.int(len(out))
}

//export rokat_noise_open_v1
func rokat_noise_open_v1(h C.uint64_t, data *C.uint8_t, n C.int, dst *C.uint8_t, capacity C.int) C.int {
	s := find(h)
	if s == nil || s.channel.Load() == nil || dst == nil || data == nil ||
		n < rn.TagSize || n > rn.MaxCiphertext || capacity < n-rn.TagSize {
		return -1
	}
	out, err := s.channel.Load().Open(bytes(dst, int(n)-rn.TagSize)[:0], bytes(data, int(n)))
	if err != nil {
		return -1
	}
	return C.int(len(out))
}

//export rokat_noise_free_v1
func rokat_noise_free_v1(h C.uint64_t) {
	handles.Delete(uint64(h))
}
