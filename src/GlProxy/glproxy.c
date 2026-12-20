/*
 * glproxy.c - opengl32.dll wrapper for the Black Beacon PC host (AMD workarounds).
 *
 * What: Unity's Windows player imports only six WGL functions from opengl32.dll and fetches every other GL function through
 *       wglGetProcAddress. This DLL exports those six (plus every legacy GL 1.x export, through thunks.asm) and forwards them to the
 *       real system opengl32.dll, and on top of that:
 *         1. hides GL_EXT_multisampled_render_to_texture / GL_OVR_multiview_multisampled_render_to_texture from Unity,
 *         2. marks the ETC2 / EAC texture formats as natively sampled in Unity's GraphicsCaps format table,
 *         3. asks for an sRGB-capable pixel format and sets Unity's "sRGB backbuffer" caps flag,
 *         4. turns the "GPU does not support linear rendering" validation jump into an unconditional jump.
 *       All four are applied ONLY when the OpenGL vendor is AMD / ATI (see is_amd_driver); on any other GPU the DLL is a pure forwarder, so an
 *       NVIDIA or Intel machine runs the original, unpatched path. The environment variable BB_GL_WORKAROUNDS overrides the detection:
 *       "on" applies the fixes on any GPU, "off" never applies them (for testing on other vendors).
 * Why:  the AMD Windows driver advertises the multisample extensions but rejects their framebuffer call, ETC2 decoded on the CPU comes out
 *       as garbage, and Unity refuses Linear colour without the sRGB caps flag. Items 2-4 poke UnityPlayer.dll 2021.3.29f1 by RVA.
 * Build: build.bat (ml64 thunks.asm, then cl /LD /O2 glproxy.c thunks.obj /link /DEF:glproxy.def /OUT:opengl32.dll)
 */
#define WIN32_LEAN_AND_MEAN
#define _CRT_SECURE_NO_WARNINGS
#include <windows.h>
#include <stdio.h>
#include <string.h>

/* user32 provides MessageBoxA, used to report a fatal load failure. */
#pragma comment(lib, "user32.lib")

/* Constants from the GL / WGL registries. */

typedef HGLRC (WINAPI *PFN_wglCreateContext)(HDC);
typedef BOOL (WINAPI *PFN_wglMakeCurrent)(HDC, HGLRC);
typedef HDC (WINAPI *PFN_wglGetCurrentDC)(void);
typedef BOOL (WINAPI *PFN_wglDeleteContext)(HGLRC);
typedef PROC (WINAPI *PFN_wglGetProcAddress)(LPCSTR);
typedef HGLRC (WINAPI *PFN_wglGetCurrentContext)(void);

static HMODULE g_real;                                   /* the real system opengl32.dll */
static PFN_wglCreateContext r_wglCreateContext;
static PFN_wglMakeCurrent r_wglMakeCurrent;
static PFN_wglGetCurrentDC r_wglGetCurrentDC;
static PFN_wglDeleteContext r_wglDeleteContext;
static PFN_wglGetProcAddress r_wglGetProcAddress;
static PFN_wglGetCurrentContext r_wglGetCurrentContext;
/* Pointer table the assembly thunks in thunks.asm jump through, and the export names that fill it. Unity (and the GLU32
 * dependency of the real opengl32.dll) look up the legacy GL 1.x entry points directly in the module named opengl32.dll,
 * so every export of the system DLL must exist here and forward to the real one. */
void *gl_fwd[362];
static const char *const k_fwd_names[362] = {
    "GlmfBeginGlsBlock",
    "GlmfCloseMetaFile",
    "GlmfEndGlsBlock",
    "GlmfEndPlayback",
    "GlmfInitPlayback",
    "GlmfPlayGlsRecord",
    "glAccum",
    "glAlphaFunc",
    "glAreTexturesResident",
    "glArrayElement",
    "glBegin",
    "glBindTexture",
    "glBitmap",
    "glBlendFunc",
    "glCallList",
    "glCallLists",
    "glClear",
    "glClearAccum",
    "glClearColor",
    "glClearDepth",
    "glClearIndex",
    "glClearStencil",
    "glClipPlane",
    "glColor3b",
    "glColor3bv",
    "glColor3d",
    "glColor3dv",
    "glColor3f",
    "glColor3fv",
    "glColor3i",
    "glColor3iv",
    "glColor3s",
    "glColor3sv",
    "glColor3ub",
    "glColor3ubv",
    "glColor3ui",
    "glColor3uiv",
    "glColor3us",
    "glColor3usv",
    "glColor4b",
    "glColor4bv",
    "glColor4d",
    "glColor4dv",
    "glColor4f",
    "glColor4fv",
    "glColor4i",
    "glColor4iv",
    "glColor4s",
    "glColor4sv",
    "glColor4ub",
    "glColor4ubv",
    "glColor4ui",
    "glColor4uiv",
    "glColor4us",
    "glColor4usv",
    "glColorMask",
    "glColorMaterial",
    "glColorPointer",
    "glCopyPixels",
    "glCopyTexImage1D",
    "glCopyTexImage2D",
    "glCopyTexSubImage1D",
    "glCopyTexSubImage2D",
    "glCullFace",
    "glDebugEntry",
    "glDeleteLists",
    "glDeleteTextures",
    "glDepthFunc",
    "glDepthMask",
    "glDepthRange",
    "glDisable",
    "glDisableClientState",
    "glDrawArrays",
    "glDrawBuffer",
    "glDrawElements",
    "glDrawPixels",
    "glEdgeFlag",
    "glEdgeFlagPointer",
    "glEdgeFlagv",
    "glEnable",
    "glEnableClientState",
    "glEnd",
    "glEndList",
    "glEvalCoord1d",
    "glEvalCoord1dv",
    "glEvalCoord1f",
    "glEvalCoord1fv",
    "glEvalCoord2d",
    "glEvalCoord2dv",
    "glEvalCoord2f",
    "glEvalCoord2fv",
    "glEvalMesh1",
    "glEvalMesh2",
    "glEvalPoint1",
    "glEvalPoint2",
    "glFeedbackBuffer",
    "glFinish",
    "glFlush",
    "glFogf",
    "glFogfv",
    "glFogi",
    "glFogiv",
    "glFrontFace",
    "glFrustum",
    "glGenLists",
    "glGenTextures",
    "glGetBooleanv",
    "glGetClipPlane",
    "glGetDoublev",
    "glGetError",
    "glGetFloatv",
    "glGetIntegerv",
    "glGetLightfv",
    "glGetLightiv",
    "glGetMapdv",
    "glGetMapfv",
    "glGetMapiv",
    "glGetMaterialfv",
    "glGetMaterialiv",
    "glGetPixelMapfv",
    "glGetPixelMapuiv",
    "glGetPixelMapusv",
    "glGetPointerv",
    "glGetPolygonStipple",
    "glGetString",
    "glGetTexEnvfv",
    "glGetTexEnviv",
    "glGetTexGendv",
    "glGetTexGenfv",
    "glGetTexGeniv",
    "glGetTexImage",
    "glGetTexLevelParameterfv",
    "glGetTexLevelParameteriv",
    "glGetTexParameterfv",
    "glGetTexParameteriv",
    "glHint",
    "glIndexMask",
    "glIndexPointer",
    "glIndexd",
    "glIndexdv",
    "glIndexf",
    "glIndexfv",
    "glIndexi",
    "glIndexiv",
    "glIndexs",
    "glIndexsv",
    "glIndexub",
    "glIndexubv",
    "glInitNames",
    "glInterleavedArrays",
    "glIsEnabled",
    "glIsList",
    "glIsTexture",
    "glLightModelf",
    "glLightModelfv",
    "glLightModeli",
    "glLightModeliv",
    "glLightf",
    "glLightfv",
    "glLighti",
    "glLightiv",
    "glLineStipple",
    "glLineWidth",
    "glListBase",
    "glLoadIdentity",
    "glLoadMatrixd",
    "glLoadMatrixf",
    "glLoadName",
    "glLogicOp",
    "glMap1d",
    "glMap1f",
    "glMap2d",
    "glMap2f",
    "glMapGrid1d",
    "glMapGrid1f",
    "glMapGrid2d",
    "glMapGrid2f",
    "glMaterialf",
    "glMaterialfv",
    "glMateriali",
    "glMaterialiv",
    "glMatrixMode",
    "glMultMatrixd",
    "glMultMatrixf",
    "glNewList",
    "glNormal3b",
    "glNormal3bv",
    "glNormal3d",
    "glNormal3dv",
    "glNormal3f",
    "glNormal3fv",
    "glNormal3i",
    "glNormal3iv",
    "glNormal3s",
    "glNormal3sv",
    "glNormalPointer",
    "glOrtho",
    "glPassThrough",
    "glPixelMapfv",
    "glPixelMapuiv",
    "glPixelMapusv",
    "glPixelStoref",
    "glPixelStorei",
    "glPixelTransferf",
    "glPixelTransferi",
    "glPixelZoom",
    "glPointSize",
    "glPolygonMode",
    "glPolygonOffset",
    "glPolygonStipple",
    "glPopAttrib",
    "glPopClientAttrib",
    "glPopMatrix",
    "glPopName",
    "glPrioritizeTextures",
    "glPushAttrib",
    "glPushClientAttrib",
    "glPushMatrix",
    "glPushName",
    "glRasterPos2d",
    "glRasterPos2dv",
    "glRasterPos2f",
    "glRasterPos2fv",
    "glRasterPos2i",
    "glRasterPos2iv",
    "glRasterPos2s",
    "glRasterPos2sv",
    "glRasterPos3d",
    "glRasterPos3dv",
    "glRasterPos3f",
    "glRasterPos3fv",
    "glRasterPos3i",
    "glRasterPos3iv",
    "glRasterPos3s",
    "glRasterPos3sv",
    "glRasterPos4d",
    "glRasterPos4dv",
    "glRasterPos4f",
    "glRasterPos4fv",
    "glRasterPos4i",
    "glRasterPos4iv",
    "glRasterPos4s",
    "glRasterPos4sv",
    "glReadBuffer",
    "glReadPixels",
    "glRectd",
    "glRectdv",
    "glRectf",
    "glRectfv",
    "glRecti",
    "glRectiv",
    "glRects",
    "glRectsv",
    "glRenderMode",
    "glRotated",
    "glRotatef",
    "glScaled",
    "glScalef",
    "glScissor",
    "glSelectBuffer",
    "glShadeModel",
    "glStencilFunc",
    "glStencilMask",
    "glStencilOp",
    "glTexCoord1d",
    "glTexCoord1dv",
    "glTexCoord1f",
    "glTexCoord1fv",
    "glTexCoord1i",
    "glTexCoord1iv",
    "glTexCoord1s",
    "glTexCoord1sv",
    "glTexCoord2d",
    "glTexCoord2dv",
    "glTexCoord2f",
    "glTexCoord2fv",
    "glTexCoord2i",
    "glTexCoord2iv",
    "glTexCoord2s",
    "glTexCoord2sv",
    "glTexCoord3d",
    "glTexCoord3dv",
    "glTexCoord3f",
    "glTexCoord3fv",
    "glTexCoord3i",
    "glTexCoord3iv",
    "glTexCoord3s",
    "glTexCoord3sv",
    "glTexCoord4d",
    "glTexCoord4dv",
    "glTexCoord4f",
    "glTexCoord4fv",
    "glTexCoord4i",
    "glTexCoord4iv",
    "glTexCoord4s",
    "glTexCoord4sv",
    "glTexCoordPointer",
    "glTexEnvf",
    "glTexEnvfv",
    "glTexEnvi",
    "glTexEnviv",
    "glTexGend",
    "glTexGendv",
    "glTexGenf",
    "glTexGenfv",
    "glTexGeni",
    "glTexGeniv",
    "glTexImage1D",
    "glTexImage2D",
    "glTexParameterf",
    "glTexParameterfv",
    "glTexParameteri",
    "glTexParameteriv",
    "glTexSubImage1D",
    "glTexSubImage2D",
    "glTranslated",
    "glTranslatef",
    "glVertex2d",
    "glVertex2dv",
    "glVertex2f",
    "glVertex2fv",
    "glVertex2i",
    "glVertex2iv",
    "glVertex2s",
    "glVertex2sv",
    "glVertex3d",
    "glVertex3dv",
    "glVertex3f",
    "glVertex3fv",
    "glVertex3i",
    "glVertex3iv",
    "glVertex3s",
    "glVertex3sv",
    "glVertex4d",
    "glVertex4dv",
    "glVertex4f",
    "glVertex4fv",
    "glVertex4i",
    "glVertex4iv",
    "glVertex4s",
    "glVertex4sv",
    "glVertexPointer",
    "glViewport",
    "wglChoosePixelFormat",
    "wglCopyContext",
    "wglCreateLayerContext",
    "wglDescribeLayerPlane",
    "wglDescribePixelFormat",
    "wglGetDefaultProcAddress",
    "wglGetLayerPaletteEntries",
    "wglGetPixelFormat",
    "wglRealizeLayerPalette",
    "wglSetLayerPaletteEntries",
    "wglSetPixelFormat",
    "wglShareLists",
    "wglSwapBuffers",
    "wglSwapLayerBuffers",
    "wglSwapMultipleBuffers",
    "wglUseFontBitmapsA",
    "wglUseFontBitmapsW",
    "wglUseFontOutlinesA",
    "wglUseFontOutlinesW"
};

/* Resolves every forwarded export in the real opengl32 into gl_fwd. */
static PROC hook_for(const char *name, PROC real);
static void patch_forward_hooks(void);
static void fill_forward_table(void)
{
    int i;
    for (i = 0; i < 362; i++) gl_fwd[i] = (void *)GetProcAddress(g_real, k_fwd_names[i]);
}


/* ---- Vendor gate ---------------------------------------------------------------------------------------------------------- */

#define GL_VENDOR_ENUM 0x1F00             /* glGetString name for the vendor string */
#define VENDOR_UNKNOWN 0                  /* no usable context yet, or only Microsoft's software one: ask again later */
#define VENDOR_AMD 1                      /* the driver reports ATI / AMD: apply the workarounds */
#define VENDOR_OTHER 2                    /* any other GPU: forward everything untouched */
#define ENV_WORKAROUNDS "BB_GL_WORKAROUNDS" /* "on" / "off" overrides the detection */
typedef const unsigned char *(APIENTRY *PFN_glGetString)(unsigned int);
static volatile LONG g_vendor = VENDOR_UNKNOWN;
static volatile LONG g_linear_patched;    /* the linear-check patch is applied at most once */
static void patch_linear_check(void);

/* Decides once whether the workarounds apply. Reads GL_VENDOR from the context that is current on this thread; Unity first makes a throw-away
 * context, which can be Microsoft's "GDI Generic" software renderer, so a Microsoft vendor string is not final and detection is retried. */
static int is_amd_driver(void)
{
    char forced[8]; const char *v; PFN_glGetString gs;
    if (g_vendor != VENDOR_UNKNOWN) return g_vendor == VENDOR_AMD;
    if (GetEnvironmentVariableA(ENV_WORKAROUNDS, forced, sizeof forced) > 0) {
        if (!_stricmp(forced, "on")) { g_vendor = VENDOR_AMD; return 1; }
        if (!_stricmp(forced, "off")) { g_vendor = VENDOR_OTHER; return 0; }
    }
    if (!g_real || !r_wglGetCurrentContext || !r_wglGetCurrentContext()) return 0;
    gs = (PFN_glGetString)GetProcAddress(g_real, "glGetString");
    v = gs ? (const char *)gs(GL_VENDOR_ENUM) : NULL;
    if (!v || strstr(v, "Microsoft")) return 0;
    g_vendor = (strstr(v, "ATI") || strstr(v, "AMD") || strstr(v, "Advanced Micro")) ? VENDOR_AMD : VENDOR_OTHER;
    return g_vendor == VENDOR_AMD;
}

/* Applies the one-off patches that need the vendor verdict (currently the linear-check bypass), as soon as the verdict is AMD. */
static void apply_amd_patches_once(void)
{
    if (!is_amd_driver()) return;
    if (InterlockedCompareExchange(&g_linear_patched, 1, 0) == 0) patch_linear_check();
}

#define UNITY_LINEAR_CHECK_JNE_RVA 0x4C5A97  /* RVA of the "jne" in the caps validation (0x4c5a70) that skips the linear-rendering error when caps+0x3e4 is set */
#define OPCODE_JNE_SHORT 0x75                /* short conditional jump "jne rel8", the byte we expect to find */
#define OPCODE_JMP_SHORT 0xEB                /* short unconditional jump "jmp rel8", what we write so the error branch is always skipped */

/* Skips Unity's "GPU or driver doesn't support linear rendering" validation by turning its conditional jump into an
 * unconditional one, in memory only (UnityPlayer.dll on disk is untouched). Verifies the original byte first so a
 * different Unity build is left alone. */
static void patch_linear_check(void)
{
    HMODULE um = GetModuleHandleA("UnityPlayer.dll"); unsigned char *p; DWORD old;
    if (!um) return;
    p = (unsigned char *)um + UNITY_LINEAR_CHECK_JNE_RVA;
    if (p[0] != OPCODE_JNE_SHORT) return;
    if (VirtualProtect(p, 1, PAGE_EXECUTE_READWRITE, &old)) {
        p[0] = OPCODE_JMP_SHORT; VirtualProtect(p, 1, old, &old); FlushInstructionCache(GetCurrentProcess(), p, 1);
    }
}

/* Copies the system opengl32.dll to opengl32_real.dll beside the executable (a distinct file name avoids the loader mistaking the
 * system DLL for this wrapper, which shares its name), loads that copy and resolves the six WGL functions. A copy that cannot be
 * loaded is fatal, so it says why instead of leaving a bare crash. */
static void init_once(void)
{
    char sys[MAX_PATH], exe[MAX_PATH], real[MAX_PATH], *slash;
    if (g_real) return;
    GetModuleFileNameA(NULL, exe, MAX_PATH);
    slash = strrchr(exe, '\\');
    if (slash) *slash = 0;
    GetSystemDirectoryA(sys, MAX_PATH);
    strcat(sys, "\\opengl32.dll");
    snprintf(real, MAX_PATH, "%s\\opengl32_real.dll", exe);
    CopyFileA(sys, real, FALSE);
    g_real = LoadLibraryA(real);
    if (!g_real) { MessageBoxA(NULL, "Could not load opengl32_real.dll (the copy of the system OpenGL library).", "Black Beacon", MB_OK | MB_ICONERROR); ExitProcess(0xBEEF); }
    r_wglCreateContext = (PFN_wglCreateContext)GetProcAddress(g_real, "wglCreateContext");
    r_wglMakeCurrent = (PFN_wglMakeCurrent)GetProcAddress(g_real, "wglMakeCurrent");
    r_wglGetCurrentDC = (PFN_wglGetCurrentDC)GetProcAddress(g_real, "wglGetCurrentDC");
    r_wglDeleteContext = (PFN_wglDeleteContext)GetProcAddress(g_real, "wglDeleteContext");
    r_wglGetProcAddress = (PFN_wglGetProcAddress)GetProcAddress(g_real, "wglGetProcAddress");
    r_wglGetCurrentContext = (PFN_wglGetCurrentContext)GetProcAddress(g_real, "wglGetCurrentContext");
    fill_forward_table();
    patch_forward_hooks();
}


/* ---- Extension hiding and ETC2 support bits -------------------------------------------------------------------- */

#define HIDDEN_EXT_SUBSTRING "multisampled_render_to_texture" /* AMD rejects its framebuffer call; Unity then falls back to renderbuffer MSAA */
#define HIDDEN_EXT_REPLACEMENT "GL_BB_hidden_extension"       /* harmless name returned in place of the hidden extension, keeps the count */

typedef const unsigned char *(APIENTRY *PFN_glGetStringi)(unsigned int, unsigned int);
typedef void (APIENTRY *PFN_cti2d)(unsigned int, int, unsigned int, int, int, int, int, const void *);
typedef void (APIENTRY *PFN_ctsi2d)(unsigned int, int, int, int, int, int, unsigned int, int, const void *);
typedef void (APIENTRY *PFN_ts2d)(unsigned int, int, unsigned int, int, int);
typedef void (APIENTRY *PFN_ti2d)(unsigned int, int, int, int, int, int, unsigned int, unsigned int, const void *);
typedef void (APIENTRY *PFN_tsi2d)(unsigned int, int, int, int, int, int, unsigned int, unsigned int, const void *);

static PFN_glGetStringi r_glGetStringi;
static PFN_cti2d r_cti2d;
static PFN_ctsi2d r_ctsi2d;
static PFN_ts2d r_ts2d;
static PFN_ti2d r_ti2d;
static PFN_tsi2d r_tsi2d;

/* glGetStringi wrapper: replaces the extension that breaks MSAA on AMD with a harmless placeholder name. */
static const unsigned char *APIENTRY hooked_glGetStringi(unsigned int name, unsigned int index)
{
    const unsigned char *s = r_glGetStringi(name, index);
    if (s && strstr((const char *)s, HIDDEN_EXT_SUBSTRING) && is_amd_driver()) return (const unsigned char *)HIDDEN_EXT_REPLACEMENT;
    return s;
}


/* ---- Unity GraphicsCaps access (UnityPlayer.dll 2021.3.29f1) ---------------------------------------------------------------- */

#define UNITY_CAPS_GLOBAL_RVA 0x1A85F80   /* RVA of the global holding the GraphicsCaps pointer in UnityPlayer.dll 2021.3.29f1 (mov rax,[rip+..] at 0x4c6290) */
#define UNITY_CAPS_FORMAT_TABLE 0x15C     /* offset in GraphicsCaps of the per-format support bitmask array (one DWORD per GraphicsFormat) */
#define UNITY_FIRST_ETC2_FORMAT 119       /* first GraphicsFormat id that is real ETC2 (RGB ETC2 sRGB) */
#define UNITY_LAST_EAC_FORMAT 128         /* last GraphicsFormat id of the ETC2/EAC block (RG Compressed EAC SNorm) */
#define UNITY_SUPPORT_SAMPLE_BIT 0x1      /* usage bit 0 of the support mask: "sampled natively by the GPU" (IsFormatSupported(fmt, 0)) */

/* Marks every ETC2 / EAC texture format as natively supported in Unity's GraphicsCaps format table. This AMD driver (OpenGL ES
 * 3.2) samples them natively, but Unity only sets the support bit for ETC1/ASTC/DXT, so it decompresses ETC2 on the CPU and that
 * path produces garbage here. Cheap enough to call on every texture upload; it only writes when a bit is still clear. */
static void enable_native_etc2(void)
{
    HMODULE um = GetModuleHandleA("UnityPlayer.dll"); unsigned char *caps; int i;
    if (!um || !is_amd_driver()) return;
    __try {
        caps = *(unsigned char **)((unsigned char *)um + UNITY_CAPS_GLOBAL_RVA);
        if (!caps) return;
        for (i = UNITY_FIRST_ETC2_FORMAT; i <= UNITY_LAST_EAC_FORMAT; i++) {
            unsigned int *p = (unsigned int *)(caps + UNITY_CAPS_FORMAT_TABLE + 4 * i);
            if (!(*p & UNITY_SUPPORT_SAMPLE_BIT)) *p |= UNITY_SUPPORT_SAMPLE_BIT;
        }
    } __except (EXCEPTION_EXECUTE_HANDLER) { }
}


/* Upload wrappers: make sure the ETC2 support bits are set before Unity's first texture upload of any kind, then forward unchanged. */
static void APIENTRY hooked_cti2d(unsigned int t, int lvl, unsigned int fmt, int w, int h, int b, int size, const void *d)
{ enable_native_etc2(); r_cti2d(t, lvl, fmt, w, h, b, size, d); }
static void APIENTRY hooked_ctsi2d(unsigned int t, int lvl, int x, int y, int w, int h, unsigned int fmt, int size, const void *d)
{ enable_native_etc2(); r_ctsi2d(t, lvl, x, y, w, h, fmt, size, d); }
static void APIENTRY hooked_ts2d(unsigned int t, int levels, unsigned int fmt, int w, int h)
{ enable_native_etc2(); r_ts2d(t, levels, fmt, w, h); }
static void APIENTRY hooked_ti2d(unsigned int t, int lvl, int ifmt, int w, int h, int b, unsigned int fmt, unsigned int type, const void *d)
{ enable_native_etc2(); r_ti2d(t, lvl, ifmt, w, h, b, fmt, type, d); }
static void APIENTRY hooked_tsi2d(unsigned int t, int lvl, int x, int y, int w, int h, unsigned int fmt, unsigned int type, const void *d)
{ enable_native_etc2(); r_tsi2d(t, lvl, x, y, w, h, fmt, type, d); }

/* Returns the hook for a function name (saving the driver's real pointer), or NULL when the name is not hooked. */

static PROC hook_for(const char *name, PROC real)
{
    if (!strcmp(name, "glGetStringi")) { r_glGetStringi = (PFN_glGetStringi)real; return (PROC)hooked_glGetStringi; }
    if (!strcmp(name, "glCompressedTexImage2D")) { r_cti2d = (PFN_cti2d)real; return (PROC)hooked_cti2d; }
    if (!strcmp(name, "glCompressedTexSubImage2D")) { r_ctsi2d = (PFN_ctsi2d)real; return (PROC)hooked_ctsi2d; }
    if (!strcmp(name, "glTexStorage2D")) { r_ts2d = (PFN_ts2d)real; return (PROC)hooked_ts2d; }
    if (!strcmp(name, "glTexImage2D")) { r_ti2d = (PFN_ti2d)real; return (PROC)hooked_ti2d; }
    if (!strcmp(name, "glTexSubImage2D")) { r_tsi2d = (PFN_tsi2d)real; return (PROC)hooked_tsi2d; }
    return NULL;
}

/* Routes the GL 1.1 texture-upload entry points (looked up in the module, not via wglGetProcAddress) through the upload hooks. */
static void patch_forward_hooks(void)
{
    int i;
    for (i = 0; i < (int)(sizeof k_fwd_names / sizeof k_fwd_names[0]); i++) {
        PROC h = hook_for(k_fwd_names[i], (PROC)gl_fwd[i]);
        if (h && gl_fwd[i]) gl_fwd[i] = (void *)h;
    }
}


/* ---- sRGB output: pixel format + Unity caps flag -------------------------------------------------------------------- */

#define WGL_FRAMEBUFFER_SRGB_CAPABLE_ARB 0x20A9   /* WGL_ARB_framebuffer_sRGB pixel-format attribute */
#define MAX_PIXEL_ATTRIBS 64                      /* room for Unity's attribute pairs plus the one we add */
#define UNITY_CAPS_SRGB_BACKBUFFER_FLAG 0x3E4     /* GraphicsCaps byte Unity treats as "the backbuffer converts linear to sRGB itself" */
typedef BOOL (WINAPI *PFN_wglChoosePixelFormatARB)(HDC, const int *, const float *, UINT, int *, UINT *);
static PFN_wglChoosePixelFormatARB r_choosePF;

/* wglChoosePixelFormatARB wrapper: asks for an sRGB-capable pixel format first (so the driver converts linear colour on
 * output when rendering in Linear colour space), and falls back to Unity's original request if none exists. */
static BOOL WINAPI hooked_choosePF(HDC dc, const int *attribs, const float *fattribs, UINT maxFormats, int *formats, UINT *numFormats)
{
    int out[MAX_PIXEL_ATTRIBS + 4], n = 0, has = 0; BOOL ok;
    if (!is_amd_driver()) return r_choosePF(dc, attribs, fattribs, maxFormats, formats, numFormats);
    if (attribs) { for (; attribs[n] != 0 && n < MAX_PIXEL_ATTRIBS - 2; n += 2) { out[n] = attribs[n]; out[n + 1] = attribs[n + 1]; if (attribs[n] == WGL_FRAMEBUFFER_SRGB_CAPABLE_ARB) { out[n + 1] = 1; has = 1; } } }
    if (!has) { out[n++] = WGL_FRAMEBUFFER_SRGB_CAPABLE_ARB; out[n++] = 1; }
    out[n] = 0;
    ok = r_choosePF(dc, out, fattribs, maxFormats, formats, numFormats);
    if (ok && numFormats && *numFormats > 0) return ok;
    return r_choosePF(dc, attribs, fattribs, maxFormats, formats, numFormats);
}

/* Sets Unity's "sRGB backbuffer" caps flag once the caps object exists, so Linear rendering is accepted and no extra conversion is attempted. */
static void force_srgb_backbuffer_flag(void)
{
    HMODULE um = GetModuleHandleA("UnityPlayer.dll"); unsigned char *caps;
    if (!um || !is_amd_driver()) return;
    __try {
        caps = *(unsigned char **)((unsigned char *)um + UNITY_CAPS_GLOBAL_RVA);
        if (caps && !caps[UNITY_CAPS_SRGB_BACKBUFFER_FLAG]) caps[UNITY_CAPS_SRGB_BACKBUFFER_FLAG] = 1;
    } __except (EXCEPTION_EXECUTE_HANDLER) { }
}

__declspec(dllexport) HGLRC WINAPI my_wglCreateContext(HDC dc) { init_once(); return r_wglCreateContext(dc); }
__declspec(dllexport) HDC WINAPI my_wglGetCurrentDC(void) { init_once(); return r_wglGetCurrentDC(); }
__declspec(dllexport) BOOL WINAPI my_wglDeleteContext(HGLRC rc) { init_once(); return r_wglDeleteContext(rc); }
__declspec(dllexport) HGLRC WINAPI my_wglGetCurrentContext(void) { init_once(); return r_wglGetCurrentContext(); }

/* wglMakeCurrent: forward, then (AMD only) apply the linear-check patch and set Unity's sRGB caps flag as soon as the caps object exists. */
__declspec(dllexport) BOOL WINAPI my_wglMakeCurrent(HDC dc, HGLRC rc)
{
    BOOL ok;
    init_once();
    ok = r_wglMakeCurrent(dc, rc);
    if (ok && rc) apply_amd_patches_once();
    force_srgb_backbuffer_flag();
    return ok;
}

/* wglGetProcAddress: pass through, except the functions we hook (glGetStringi, the texture uploads, wglChoosePixelFormatARB). */
__declspec(dllexport) PROC WINAPI my_wglGetProcAddress(LPCSTR name)
{
    PROC p;
    init_once();
    p = r_wglGetProcAddress(name);
    apply_amd_patches_once();
    if (p && name) { PROC h = hook_for(name, p); if (h) return h; }
    if (p && name && strcmp(name, "wglChoosePixelFormatARB") == 0) { r_choosePF = (PFN_wglChoosePixelFormatARB)p; return (PROC)hooked_choosePF; }
    return p;
}


BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID reserved)
{
    (void)h; (void)reason; (void)reserved;
    return TRUE;
}
