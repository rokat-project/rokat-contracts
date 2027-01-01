//go:build linux && amd64 && cgo && rokat_coreclr

package rokatnoise

/*
#define _GNU_SOURCE
#include <dlfcn.h>
#include <signal.h>
#include <string.h>

#cgo LDFLAGS: -ldl

// Go's c-shared startup adds SA_ONSTACK even to a pre-existing CoreCLR
// activation handler. Its stack walk can exhaust the 16 KiB alternate
// stack on .NET 11. See golang/go#78883 and dotnet/runtime#110368.
//
// This private symbol binds calls from this shared object only. Use
// glibc's versioned __sigaction (same implementation as its weak alias
// sigaction) for all real operations. Leave the CLR's
// dedicated SIGRTMIN handler exactly as installed. Never replace a signal
// handler, affect a Go handler, or interpose on the host's libc calls.
extern int __sigaction(int, const struct sigaction *, struct sigaction *);

__attribute__((visibility("hidden")))
int rokat_host_sigaction(int, const struct sigaction *, struct sigaction *) __asm__("sigaction");

__attribute__((visibility("hidden")))
int rokat_host_sigaction(int signal_number, const struct sigaction *next, struct sigaction *previous) {
    if (next && signal_number == SIGRTMIN &&
        (next->sa_flags & (SA_ONSTACK | SA_SIGINFO)) == (SA_ONSTACK | SA_SIGINFO)) {
        struct sigaction current;
        Dl_info owner;
        if (__sigaction(signal_number, NULL, &current) == 0 &&
            (current.sa_flags & (SA_ONSTACK | SA_SIGINFO)) == SA_SIGINFO &&
            current.sa_sigaction == next->sa_sigaction &&
            dladdr((void *)current.sa_sigaction, &owner) && owner.dli_fname) {
            const char *name = strrchr(owner.dli_fname, '/');
            if (strcmp(name ? name + 1 : owner.dli_fname, "libcoreclr.so") == 0) {
                if (previous) *previous = current;
                return 0;
            }
        }
    }
    return __sigaction(signal_number, next, previous);
}
*/
import "C"
