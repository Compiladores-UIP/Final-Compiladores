/* Calculadora Win32 generada por el compilador del Tema 4 a partir del XML del Tema 11. */
#include <windows.h>
#include <stdio.h>
#include <string.h>
#include "config.h"
#include "engine.h"

typedef struct { int col, row, span; const wchar_t *label; const char *ins; int action; int kind; } Btn;
enum { A_INS, A_CLEAR, A_BACK, A_EVAL };
enum { K_DIGIT, K_OP, K_EQ, K_CTL, K_SCI };

static const Btn BTNS[] = {
#include "buttons.h"
};
#define NBTN ((int)(sizeof(BTNS) / sizeof(BTNS[0])))

static char expr[256] = "", result[64] = "";
static int just_eval = 0, res_err = 0;
static HWND hwnd;

static void clear_all(void) { expr[0] = 0; result[0] = 0; just_eval = 0; res_err = 0; }

static void insert(const char *s) {
    if (just_eval) {
        int starts_new = isdigit((unsigned char)s[0]) || s[0] == '.' || isalpha((unsigned char)s[0]) || s[0] == '(';
        if (starts_new || res_err) expr[0] = 0;
        else { strncpy(expr, result, sizeof expr - 1); expr[sizeof expr - 1] = 0; }
        result[0] = 0; just_eval = 0; res_err = 0;
    }
    if (strlen(expr) + strlen(s) < sizeof expr - 1) strcat(expr, s);
}

static void backspace(void) {
    if (just_eval) { clear_all(); return; }
    size_t n = strlen(expr);
    if (n) expr[n - 1] = 0;
}

static void do_eval(void) {
    if (!expr[0]) return;
    res_err = calc_eval(expr, result, sizeof result, DECIMALS) != 0;
    just_eval = 1;
}

static void press(const Btn *b) {
    switch (b->action) {
        case A_CLEAR: clear_all(); break;
        case A_BACK: backspace(); break;
        case A_EVAL: do_eval(); break;
        default: insert(b->ins);
    }
    InvalidateRect(hwnd, NULL, FALSE);
}

#define MARGIN 10
#define DISP_H 100

static RECT btn_rect(int i, int W, int H) {
    int top = MARGIN + DISP_H + MARGIN;
    int cw = (W - MARGIN * (GRID_COLS + 1)) / GRID_COLS;
    int ch = (H - top - MARGIN * GRID_ROWS) / GRID_ROWS;
    RECT r;
    r.left = MARGIN + BTNS[i].col * (cw + MARGIN);
    r.top = top + BTNS[i].row * (ch + MARGIN);
    r.right = r.left + BTNS[i].span * cw + (BTNS[i].span - 1) * MARGIN;
    r.bottom = r.top + ch;
    return r;
}

static COLORREF text_on(COLORREF c) {
    int l = (GetRValue(c) * 299 + GetGValue(c) * 587 + GetBValue(c) * 114) / 1000;
    return l > 140 ? RGB(20, 20, 20) : RGB(250, 250, 250);
}

static HFONT mkfont(int h, int weight) {
    return CreateFontW(-h, 0, 0, 0, weight, 0, 0, 0, DEFAULT_CHARSET, 0, 0, CLEARTYPE_QUALITY, 0, L"Segoe UI");
}

static void to_wide(const char *s, wchar_t *w, int n) {
    MultiByteToWideChar(CP_UTF8, 0, s, -1, w, n);
    for (wchar_t *p = w; *p; p++) { if (*p == L'*') *p = 0x00D7; else if (*p == L'/') *p = 0x00F7; }
}

static void paint(HDC dc, int W, int H) {
    HBRUSH br = CreateSolidBrush(COL_FONDO);
    RECT all = { 0, 0, W, H };
    FillRect(dc, &all, br); DeleteObject(br);
    SetBkMode(dc, TRANSPARENT);

    RECT d = { MARGIN, MARGIN, W - MARGIN, MARGIN + DISP_H };
    br = CreateSolidBrush(COL_PANTALLA);
    HGDIOBJ ob = SelectObject(dc, br), op = SelectObject(dc, GetStockObject(NULL_PEN));
    RoundRect(dc, d.left, d.top, d.right, d.bottom, 14, 14);
    SelectObject(dc, ob); SelectObject(dc, op); DeleteObject(br);

    wchar_t w[300];
    HFONT fs = mkfont(18, FW_NORMAL), fb = mkfont(42, FW_SEMIBOLD);
    SetTextColor(dc, COL_TEXTO);
    RECT t1 = { d.left + 14, d.top + 8, d.right - 14, d.top + 36 };
    SelectObject(dc, fs);
    to_wide(just_eval ? expr : "", w, 300);
    DrawTextW(dc, w, -1, &t1, DT_RIGHT | DT_SINGLELINE | DT_NOPREFIX);
    RECT t2 = { d.left + 14, d.top + 36, d.right - 14, d.bottom - 6 };
    SelectObject(dc, fb);
    const char *main_txt = result[0] ? result : (expr[0] ? expr : "0");
    if (res_err) { DeleteObject(fb); fb = mkfont(22, FW_SEMIBOLD); SelectObject(dc, fb); SetTextColor(dc, RGB(220, 60, 60)); }
    to_wide(main_txt, w, 300);
    DrawTextW(dc, w, -1, &t2, DT_RIGHT | DT_SINGLELINE | DT_VCENTER | DT_NOPREFIX);
    DeleteObject(fs); DeleteObject(fb);

    int ch = (H - (MARGIN * 2 + DISP_H) - MARGIN * GRID_ROWS) / GRID_ROWS;
    HFONT fbtn = mkfont(ch / 3 < 14 ? 14 : (ch / 3 > 26 ? 26 : ch / 3), FW_SEMIBOLD);
    SelectObject(dc, fbtn);
    for (int i = 0; i < NBTN; i++) {
        RECT r = btn_rect(i, W, H);
        COLORREF c = BTNS[i].kind == K_OP ? COL_OPERADORES : BTNS[i].kind == K_EQ ? COL_IGUAL : COL_BOTONES;
        br = CreateSolidBrush(c);
        ob = SelectObject(dc, br); op = SelectObject(dc, GetStockObject(NULL_PEN));
        RoundRect(dc, r.left, r.top, r.right, r.bottom, 12, 12);
        SelectObject(dc, ob); SelectObject(dc, op); DeleteObject(br);
        SetTextColor(dc, text_on(c));
        DrawTextW(dc, BTNS[i].label, -1, &r, DT_CENTER | DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX);
    }
    DeleteObject(fbtn);
}

static LRESULT CALLBACK WndProc(HWND h, UINT m, WPARAM wp, LPARAM lp) {
    switch (m) {
        case WM_ERASEBKGND: return 1;
        case WM_PAINT: {
            PAINTSTRUCT ps; HDC dc = BeginPaint(h, &ps);
            RECT c; GetClientRect(h, &c);
            HDC mem = CreateCompatibleDC(dc);
            HBITMAP bmp = CreateCompatibleBitmap(dc, c.right, c.bottom);
            HGDIOBJ old = SelectObject(mem, bmp);
            paint(mem, c.right, c.bottom);
            BitBlt(dc, 0, 0, c.right, c.bottom, mem, 0, 0, SRCCOPY);
            SelectObject(mem, old); DeleteObject(bmp); DeleteDC(mem);
            EndPaint(h, &ps);
            return 0;
        }
        case WM_LBUTTONDOWN: {
            RECT c; GetClientRect(h, &c);
            POINT pt = { LOWORD(lp), HIWORD(lp) };
            for (int i = 0; i < NBTN; i++) {
                RECT r = btn_rect(i, c.right, c.bottom);
                if (PtInRect(&r, pt)) { press(&BTNS[i]); break; }
            }
            return 0;
        }
        case WM_CHAR: {
            wchar_t ch = (wchar_t)wp;
            if (ch > 0 && ch < 128 && strchr("0123456789.+-*/()^%", (int)ch)) { char s[2] = { (char)ch, 0 }; insert(s); }
            else if (ch == L'\r' || ch == L'=') do_eval();
            else if (ch == L'\b') backspace();
            else if (ch == L'c' || ch == L'C') clear_all();
            InvalidateRect(h, NULL, FALSE);
            return 0;
        }
        case WM_KEYDOWN:
            if (wp == VK_ESCAPE) { clear_all(); InvalidateRect(h, NULL, FALSE); }
            return 0;
        case WM_DESTROY: PostQuitMessage(0); return 0;
    }
    return DefWindowProcW(h, m, wp, lp);
}

int WINAPI WinMain(HINSTANCE hi, HINSTANCE hp, LPSTR cmd, int show) {
    (void)hp; (void)cmd;
    WNDCLASSW wc = { 0 };
    wc.lpfnWndProc = WndProc;
    wc.hInstance = hi;
    wc.hCursor = LoadCursor(NULL, IDC_ARROW);
    wc.lpszClassName = L"CalcTallerWnd";
    RegisterClassW(&wc);
    DWORD style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;
    RECT r = { 0, 0, WIN_W, WIN_H };
    AdjustWindowRect(&r, style, FALSE);
    hwnd = CreateWindowW(L"CalcTallerWnd", APP_TITLE, style, CW_USEDEFAULT, CW_USEDEFAULT,
                         r.right - r.left, r.bottom - r.top, NULL, NULL, hi, NULL);
    ShowWindow(hwnd, show);
    UpdateWindow(hwnd);
    MSG msg;
    while (GetMessageW(&msg, NULL, 0, 0) > 0) { TranslateMessage(&msg); DispatchMessageW(&msg); }
    return (int)msg.wParam;
}
