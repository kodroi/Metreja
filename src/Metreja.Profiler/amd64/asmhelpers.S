// Metreja Profiler - x64 Assembly Stubs for ELT3 Hooks (System V ABI, Linux)
//
// ELT3WithInfo callbacks receive:
//   RDI = FunctionIDOrClientID (UINT_PTR)
//   RSI = COR_PRF_ELT_INFO (UINT_PTR)
//
// These stubs save/restore all volatile registers (RAX, RCX, RDX, RSI, RDI,
// R8-R11, XMM0-XMM7) so the hook is transparent to the CLR.
//
// Stack alignment:
//   On entry: RSP mod 16 == 8 (return address pushed)
//   9 GPR pushes (72 bytes): RSP mod 16 == 0
//   SUB RSP, 128 for XMM0-XMM7: RSP mod 16 == 0 at the call

.intel_syntax noprefix
.text

.macro SAVE_REGS
    push    rax
    push    rcx
    push    rdx
    push    rsi
    push    rdi
    push    r8
    push    r9
    push    r10
    push    r11

    sub     rsp, 128
    movdqu  [rsp+0],   xmm0
    movdqu  [rsp+16],  xmm1
    movdqu  [rsp+32],  xmm2
    movdqu  [rsp+48],  xmm3
    movdqu  [rsp+64],  xmm4
    movdqu  [rsp+80],  xmm5
    movdqu  [rsp+96],  xmm6
    movdqu  [rsp+112], xmm7
.endm

.macro RESTORE_REGS
    movdqu  xmm0, [rsp+0]
    movdqu  xmm1, [rsp+16]
    movdqu  xmm2, [rsp+32]
    movdqu  xmm3, [rsp+48]
    movdqu  xmm4, [rsp+64]
    movdqu  xmm5, [rsp+80]
    movdqu  xmm6, [rsp+96]
    movdqu  xmm7, [rsp+112]
    add     rsp, 128

    pop     r11
    pop     r10
    pop     r9
    pop     r8
    pop     rdi
    pop     rsi
    pop     rdx
    pop     rcx
    pop     rax
.endm

.macro NAKED_STUB name, target
    .globl \name
    .type \name, @function
    .p2align 4
\name:
    SAVE_REGS
    call    \target@PLT
    RESTORE_REGS
    ret
    .size \name, .-\name
.endm

NAKED_STUB EnterNaked, EnterStub
NAKED_STUB LeaveNaked, LeaveStub
NAKED_STUB TailcallNaked, TailcallStub

.section .note.GNU-stack, "", @progbits
