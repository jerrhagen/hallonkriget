/*
  Håller luckan i motorns ljudtråd öppen, så att kraschen i docs/granskning/stabilitet.md (31 december 2026) kommer när man vill i stället
  för en gång på hundra. Motorn är den vanliga: Godot 4.4.1-stable .NET för Linux (x86_64). Biblioteket byter ett enda anrop i minnet, det
  som kopierar bussarnas namn ur bus_details i AudioServer::_mix_step, mot samma anrop med en sömn före vart n:te.

       gcc -O2 -shared -fPIC -o /tmp/ljudlucka.so docs/granskning/ljudlucka.c
       LD_PRELOAD=/tmp/ljudlucka.so $GODOT --headless --path game --audio-driver Dummy --fixed-fps 60 -- --karta=grannarna \
           --snabbstart --spola=5 --dator --platser --fro=1 --klicka="v1200;slut"; echo $?

  LJUDLUCKA_VAR=1201 säger hur ofta (ett tal som inte går jämnt upp med sex: namnen är sex, och det första är det som blir skräp) och
  LJUDLUCKA_US=20000 hur länge, i mikrosekunder. Med en annan motor säger det till och gör ingenting: då ska adresserna letas upp på nytt.
*/
#define _GNU_SOURCE
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>
#define CALLSITE 0x393ef03UL
static unsigned long n, every = 1201; static int us = 20000;
__attribute__((used)) void ljudlucka(void) { if (++n % every == 0) usleep(us); }
__asm__(".text\n.globl tramp\ntramp:\n push %rbp\n mov %rsp,%rbp\n push %rax\n push %rcx\n push %rdx\n push %rsi\n push %rdi\n push %r8\n push %r9\n push %r10\n push %r11\n"
        " sub $1040,%rsp\n and $-16,%rsp\n fxsave (%rsp)\n call ljudlucka@PLT\n fxrstor (%rsp)\n lea -72(%rbp),%rsp\n pop %r11\n pop %r10\n pop %r9\n pop %r8\n pop %rdi\n pop %rsi\n pop %rdx\n pop %rcx\n pop %rax\n pop %rbp\n push $0x47abd60\n ret\n");
extern void tramp(void);
__attribute__((constructor)) static void init(void) {
    char exe[512] = {0}; if (readlink("/proc/self/exe", exe, 511) < 0 || !strstr(exe, "Godot_v4.4.1-stable_mono_linux.x86_64")) return;
    static const unsigned char want[5] = {0xe8, 0x58, 0xce, 0xe6, 0x00};
    if (memcmp((void *)CALLSITE, want, 5)) { fprintf(stderr, "Ljudluckan: fel motor\n"); return; }
    if (getenv("LJUDLUCKA_VAR")) every = atol(getenv("LJUDLUCKA_VAR"));
    if (getenv("LJUDLUCKA_US")) us = atoi(getenv("LJUDLUCKA_US"));
    unsigned char *low = mmap(0, 4096, PROT_READ | PROT_WRITE | PROT_EXEC, MAP_PRIVATE | MAP_ANONYMOUS | MAP_32BIT, -1, 0);
    low[0] = 0x49; low[1] = 0xbb; void *t = (void *)tramp; memcpy(low + 2, &t, 8); low[10] = 0x41; low[11] = 0xff; low[12] = 0xe3; // mov r11,t; jmp r11
    int32_t rel = (int32_t)((uintptr_t)low - (CALLSITE + 5));
    uintptr_t page = CALLSITE & ~4095UL;
    mprotect((void *)page, 8192, PROT_READ | PROT_WRITE | PROT_EXEC); memcpy((void *)(CALLSITE + 1), &rel, 4); mprotect((void *)page, 8192, PROT_READ | PROT_EXEC);
    fprintf(stderr, "Ljudluckan: öppen, var %lu:e, %d us\n", every, us);
}
