package rokatnoise

// Initiate starts NX with a fresh ephemeral key.
func Initiate() (*Pending, []byte, error) { return initiate(nil) }

// Accept reconstructs the responder's static public key from its independent
// X25519 private key and generates a fresh ephemeral key for this connection.
func Accept(private, hello []byte) (*Channel, []byte, error) { return accept(private, hello, nil) }
