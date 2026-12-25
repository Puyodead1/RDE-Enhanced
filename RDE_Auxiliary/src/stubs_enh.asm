; RDE_Auxiliary for GTA V Enhanced: mid-function stubs.
; Each stub is entered by a 14-byte absolute jmp at its site (core.cpp DetourSite) with the game's registers
; intact. It saves every volatile register, the flags and xmm0-5, calls a C++ handler (dispatch.cpp, blip.cpp,
; spotlights.cpp) with the registers the Enhanced code has live at that site, restores everything and leaves
; through the relocated copy of the overwritten instructions (g_tramp_*) or a fixed resume address.

EXTERN H_D665:PROC, H_D562:PROC, H_D406:PROC, H_D261:PROC, H_D240:PROC
EXTERN H_B1:PROC, H_B2:PROC, H_SpotInline:PROC
EXTERN g_tramp_D665:QWORD, g_tramp_D562:QWORD, g_tramp_D406:QWORD, g_tramp_D261:QWORD
EXTERN g_resume_D240:QWORD
EXTERN g_tramp_B1:QWORD, g_skip_B1:QWORD, g_tramp_B2:QWORD
EXTERN g_tramp_SpotA:QWORD, g_resume_SpotA:QWORD, g_tramp_SpotB:QWORD, g_resume_SpotB:QWORD

; Frame after ENTER_STUB: rbp = rsp after the pushes; the game's rsp at the site = rbp + 48h.
GAME_RSP EQU 48h

ENTER_STUB MACRO
    pushfq
    push rax
    push rcx
    push rdx
    push r8
    push r9
    push r10
    push r11
    push rbp
    mov  rbp, rsp
    and  rsp, -16
    sub  rsp, 80h                      ; 20h shadow + 6 xmm
    movdqu [rsp+20h], xmm0
    movdqu [rsp+30h], xmm1
    movdqu [rsp+40h], xmm2
    movdqu [rsp+50h], xmm3
    movdqu [rsp+60h], xmm4
    movdqu [rsp+70h], xmm5
ENDM

LEAVE_STUB MACRO
    movdqu xmm0, [rsp+20h]
    movdqu xmm1, [rsp+30h]
    movdqu xmm2, [rsp+40h]
    movdqu xmm3, [rsp+50h]
    movdqu xmm4, [rsp+60h]
    movdqu xmm5, [rsp+70h]
    mov  rsp, rbp
    pop  rbp
    pop  r11
    pop  r10
    pop  r9
    pop  r8
    pop  rdx
    pop  rcx
    pop  rax
    popfq
ENDM

.code

; E0x12e64e0 (Legacy pattern #1 +665): rdx = new ped, [rsi+8] = dispatch type.
Stub_D665 PROC
    ENTER_STUB
    mov  rcx, rdx
    mov  edx, dword ptr [rsi+8]
    call H_D665
    LEAVE_STUB
    jmp  qword ptr [g_tramp_D665]
Stub_D665 ENDP

; E0x12e6472 (Legacy pattern #1 +562): rdi = new vehicle (Legacy r15), [rsi+8] = dispatch type.
Stub_D562 PROC
    ENTER_STUB
    mov  rcx, rdi
    mov  edx, dword ptr [rsi+8]
    call H_D562
    LEAVE_STUB
    jmp  qword ptr [g_tramp_D562]
Stub_D562 ENDP

; E0xd6e511 (Legacy +406): r12 = ped (Legacy rdi), record = rdi+r13 (Legacy rbx).
Stub_D406 PROC
    ENTER_STUB
    mov  rcx, r12
    lea  rdx, [rdi+r13]
    call H_D406
    LEAVE_STUB
    jmp  qword ptr [g_tramp_D406]
Stub_D406 ENDP

; E0x12ea08e (Legacy +261): rsi = new order object or 0; the 60h-byte buffer is at the game's rsp+20h.
Stub_D261 PROC
    ENTER_STUB
    mov  rcx, rsi
    lea  rdx, [rbp + GAME_RSP + 20h]
    call H_D261
    LEAVE_STUB
    jmp  qword ptr [g_tramp_D261]
Stub_D261 ENDP

; E0x12f3926 (Legacy split +240..+260): rbx = ped. Replaces the game's "ped type = 6" write; replays
; lea r14,[rsi+38h] (the one live instruction in the skipped range) and resumes at E0x12f3940.
Stub_D240 PROC
    ENTER_STUB
    mov  rcx, rbx
    call H_D240
    LEAVE_STUB
    lea  r14, [rsi+38h]
    jmp  qword ptr [g_resume_D240]
Stub_D240 ENDP

; E0x12c9ec4 (Legacy BlipCtrl #1): r15 = ped (Legacy rbx). True -> skip the ped (the jg target).
Stub_B1 PROC
    ENTER_STUB
    mov  rcx, r15
    call H_B1
    test al, al
    jnz  skip
    LEAVE_STUB
    jmp  qword ptr [g_tramp_B1]
skip:
    LEAVE_STUB
    jmp  qword ptr [g_skip_B1]
Stub_B1 ENDP

; E0x12cab80 (Legacy BlipCtrl #2, function entry): UI tick.
Stub_B2 PROC
    ENTER_STUB
    call H_B2
    LEAVE_STUB
    jmp  qword ptr [g_tramp_B2]
Stub_B2 ENDP

; E0xe22160: inlined spotlight getter in E0xe219d0. Vehicle r15, result rdi, resume E0xe2218a.
Stub_SpotA PROC
    ENTER_STUB
    mov  rcx, r15
    call H_SpotInline
    test rax, rax
    jz   Stub_SpotA_orig
    mov  rdi, rax
    LEAVE_STUB
    jmp  qword ptr [g_resume_SpotA]
Stub_SpotA_orig:
    LEAVE_STUB
    jmp  qword ptr [g_tramp_SpotA]
Stub_SpotA ENDP

; E0xee3ea2: inlined spotlight getter in E0xee3e10. Vehicle rdi (may be 0), result rbx, resume E0xee3ed9.
Stub_SpotB PROC
    ENTER_STUB
    mov  rcx, rdi
    call H_SpotInline
    test rax, rax
    jz   Stub_SpotB_orig
    mov  rbx, rax
    LEAVE_STUB
    jmp  qword ptr [g_resume_SpotB]
Stub_SpotB_orig:
    LEAVE_STUB
    jmp  qword ptr [g_tramp_SpotB]
Stub_SpotB ENDP

; ---------------------------------------------------------------- inlined vehicle-set lookups (vehsets.cpp)
; Each copy of the getter's loop gets a stub: call the real getter (SixStarResponse hooks it) with the copy's hash;
; found -> set the copy's variant registers, redo the copy's three loads, go to its found label; not found -> redo the
; loads and run the copy's own loop. The variant registers are non-volatile, so they survive LEAVE_STUB; the loads go
; after LEAVE_STUB because they target volatile registers or rbp.
EXTERN g_vs_getter:QWORD, g_vs_pNet:QWORD, g_vs_pByte:QWORD, g_vs_pArr:QWORD
EXTERN g_vsA_loop:QWORD, g_vsA_found:QWORD, g_vsB1_loop:QWORD, g_vsB1_found:QWORD
EXTERN g_vsB2_loop:QWORD, g_vsB2_found:QWORD, g_vsB3_loop:QWORD, g_vsB3_found:QWORD
EXTERN g_vsC_loop:QWORD, g_vsC_found:QWORD, g_vsD_loop:QWORD, g_vsD_found:QWORD

; dst32 = dword [net]; dst8 = byte [flag] (zero-extended); dst64 = qword [array]; then xor idx,idx (the window).
VS_LOADS MACRO rNet, rNet32, rByte, rByte32, rArr, rIdx32
    mov   rNet, qword ptr [g_vs_pNet]
    mov   rNet32, dword ptr [rNet]
    mov   rByte, qword ptr [g_vs_pByte]
    movzx rByte32, byte ptr [rByte]
    mov   rArr, qword ptr [g_vs_pArr]
    mov   rArr, qword ptr [rArr]
    xor   rIdx32, rIdx32
ENDM

; E0x12e2822 in E0x12e27a0. Hash r8d. Window: edx, ebp, r10, xor ecx. Found E0x12e28a1: variant = rsi+rdi.
Stub_VS_A PROC
    ENTER_STUB
    mov  ecx, r8d
    call qword ptr [g_vs_getter]
    test rax, rax
    jz   Stub_VS_A_miss
    mov  rsi, rax
    xor  edi, edi
    LEAVE_STUB
    VS_LOADS rdx, edx, rbp, ebp, r10, ecx
    jmp  qword ptr [g_vsA_found]
Stub_VS_A_miss:
    LEAVE_STUB
    VS_LOADS rdx, edx, rbp, ebp, r10, ecx
    jmp  qword ptr [g_vsA_loop]
Stub_VS_A ENDP

; E0x12e2b0c in E0x12e2a60. Hash r9d. Window: eax, edi, rsi, xor ebp. Found E0x12e2b93: variant = rbx+r14.
Stub_VS_B1 PROC
    ENTER_STUB
    mov  ecx, r9d
    call qword ptr [g_vs_getter]
    test rax, rax
    jz   Stub_VS_B1_miss
    mov  rbx, rax
    xor  r14d, r14d
    LEAVE_STUB
    VS_LOADS rax, eax, rdi, edi, rsi, ebp
    jmp  qword ptr [g_vsB1_found]
Stub_VS_B1_miss:
    LEAVE_STUB
    VS_LOADS rax, eax, rdi, edi, rsi, ebp
    jmp  qword ptr [g_vsB1_loop]
Stub_VS_B1 ENDP

; E0x12e2ca8 in E0x12e2a60. Hash r8d. Window: edx, ebx, rsi, xor edi. Found E0x12e2d13: variant = r15+r13.
Stub_VS_B2 PROC
    ENTER_STUB
    mov  ecx, r8d
    call qword ptr [g_vs_getter]
    test rax, rax
    jz   Stub_VS_B2_miss
    mov  r15, rax
    xor  r13d, r13d
    LEAVE_STUB
    VS_LOADS rdx, edx, rbx, ebx, rsi, edi
    jmp  qword ptr [g_vsB2_found]
Stub_VS_B2_miss:
    LEAVE_STUB
    VS_LOADS rdx, edx, rbx, ebx, rsi, edi
    jmp  qword ptr [g_vsB2_loop]
Stub_VS_B2 ENDP

; E0x12e2f0c in E0x12e2a60. Hash r8d. Window: edx, ebp, rsi, xor edi. Found E0x12e2f7f: variant = rbx.
Stub_VS_B3 PROC
    ENTER_STUB
    mov  ecx, r8d
    call qword ptr [g_vs_getter]
    test rax, rax
    jz   Stub_VS_B3_miss
    mov  rbx, rax
    LEAVE_STUB
    VS_LOADS rdx, edx, rbp, ebp, rsi, edi
    jmp  qword ptr [g_vsB3_found]
Stub_VS_B3_miss:
    LEAVE_STUB
    VS_LOADS rdx, edx, rbp, ebp, rsi, edi
    jmp  qword ptr [g_vsB3_loop]
Stub_VS_B3 ENDP

; E0x12e9b61 in E0x12e9ae0. Hash r8d. Window: r11d, edi, r10, xor esi. Found E0x12e9be7: variant = r13-rbx, and the
; call after it gets rcx = variant+4 (the copy's walking pointer).
Stub_VS_C PROC
    ENTER_STUB
    mov  ecx, r8d
    call qword ptr [g_vs_getter]
    test rax, rax
    jz   Stub_VS_C_miss
    mov  r13, rax
    xor  ebx, ebx
    LEAVE_STUB
    VS_LOADS r11, r11d, rdi, edi, r10, esi
    lea  rcx, [r13+4]
    jmp  qword ptr [g_vsC_found]
Stub_VS_C_miss:
    LEAVE_STUB
    VS_LOADS r11, r11d, rdi, edi, r10, esi
    jmp  qword ptr [g_vsC_loop]
Stub_VS_C ENDP

; E0x12ec06a in E0x12ebfe0. Hash r8d. Window: edx, ebp, r10, xor ecx. Found E0x12ec0f1: variant = rsi+rdi.
Stub_VS_D PROC
    ENTER_STUB
    mov  ecx, r8d
    call qword ptr [g_vs_getter]
    test rax, rax
    jz   Stub_VS_D_miss
    mov  rsi, rax
    xor  edi, edi
    LEAVE_STUB
    VS_LOADS rdx, edx, rbp, ebp, r10, ecx
    jmp  qword ptr [g_vsD_found]
Stub_VS_D_miss:
    LEAVE_STUB
    VS_LOADS rdx, edx, rbp, ebp, r10, ecx
    jmp  qword ptr [g_vsD_loop]
Stub_VS_D ENDP

; Exported, empty, and padded on purpose: SixStarResponse's UIHook puts an EasyHook LocalHook on this export to run
; its per-frame work on the game's main thread. The original is 2 x 5-byte nop + ret; a C++ {} compiles to a 3-byte
; "ret 0", which EasyHook cannot relocate. 16 bytes of nops leave room for any EasyHook jump.
ALIGN 16
OncePerUiTick PROC
    db 0Fh, 1Fh, 84h, 00h, 00h, 00h, 00h, 00h   ; 8-byte nop
    db 0Fh, 1Fh, 84h, 00h, 00h, 00h, 00h, 00h   ; 8-byte nop
    ret
OncePerUiTick ENDP

END
