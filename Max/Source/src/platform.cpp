// Nordspur platform layer, Claude stage: Win32 window, direct ANGLE swap chain, WinMM audio, input.
#define WIN32_LEAN_AND_MEAN
#define UNICODE
#define NOMINMAX
#include <windows.h>
#include <windowsx.h>
#include <mmsystem.h>
#include <node_api.h>
#include <algorithm>
#include <vector>
#include <string>
#pragma comment(lib,"winmm.lib")
#pragma comment(lib,"user32.lib")
#pragma comment(lib,"gdi32.lib")
using std::max;using std::min;
static HWND wnd;
static int W,H;
static bool done=false,full=false,shown=false;
static RECT windowed;
static std::vector<int> events;
static RECT viewport(){
 RECT r;GetClientRect(wnd,&r);int cw=max(1L,r.right),ch=max(1L,r.bottom);
 int w=min(cw,int((long long)ch*W/H)),h=int((long long)w*H/W);
 return {(cw-w)/2,(ch-h)/2,(cw+w)/2,(ch+h)/2};
}
static void screenMode(bool on){
 if(on==full)return;full=on;
 if(full){GetWindowRect(wnd,&windowed);MONITORINFO m{sizeof(m)};GetMonitorInfo(MonitorFromWindow(wnd,MONITOR_DEFAULTTONEAREST),&m);RECT r=m.rcMonitor;
 SetWindowLong(wnd,GWL_STYLE,WS_VISIBLE|WS_POPUP);SetWindowPos(wnd,HWND_TOP,r.left,r.top,r.right-r.left,r.bottom-r.top,SWP_FRAMECHANGED);}
 else{SetWindowLong(wnd,GWL_STYLE,WS_VISIBLE|WS_OVERLAPPEDWINDOW);SetWindowPos(wnd,0,windowed.left,windowed.top,windowed.right-windowed.left,windowed.bottom-windowed.top,SWP_NOZORDER|SWP_FRAMECHANGED);}
}
static LRESULT CALLBACK handle(HWND h,UINT m,WPARAM k,LPARAM p){
 auto push=[](int a,int b=0,int c=0){events.insert(events.end(),{a,b,c});};
 switch(m){
 case WM_CLOSE:done=true;push(-1);return 0;
 case WM_ERASEBKGND:return 1;
 case WM_PAINT:{PAINTSTRUCT ps;auto dc=BeginPaint(h,&ps);if(!shown)FillRect(dc,&ps.rcPaint,(HBRUSH)GetStockObject(BLACK_BRUSH));EndPaint(h,&ps);return 0;}
 case WM_SYSKEYDOWN:if(k==VK_RETURN&&!(p&(1<<30))){screenMode(!full);return 0;}
 if(k==VK_F10){push(1,int(k));return 0;}break;
 case WM_SYSCHAR:if(k==VK_RETURN)return 0;break;
 case WM_KEYDOWN:if(p&(1<<30))return 0;
 if(k==VK_F11)screenMode(!full);else push(1,int(k));return 0;
 case WM_KEYUP:push(2,int(k));return 0;
 case WM_MOUSEWHEEL:push(3,GET_WHEEL_DELTA_WPARAM(k));return 0;
 case WM_KILLFOCUS:push(7);return 0;
 case WM_SETCURSOR:if(LOWORD(p)==HTCLIENT&&full){static int hide=0;SetCursor(LoadCursor(NULL,IDC_ARROW));return TRUE;}break;
 case WM_MOUSEMOVE:case WM_LBUTTONDOWN:case WM_LBUTTONUP:case WM_RBUTTONDOWN:{
 if(!wnd)break;auto v=viewport();int x=(GET_X_LPARAM(p)-v.left)*W/max(1L,v.right-v.left),y=(GET_Y_LPARAM(p)-v.top)*H/max(1L,v.bottom-v.top);
 if(m==WM_LBUTTONDOWN)SetCapture(h);if(m==WM_LBUTTONUP)ReleaseCapture();
 push(m==WM_MOUSEMOVE?4:m==WM_LBUTTONDOWN?5:m==WM_LBUTTONUP?6:8,x,y);return 0;}
 }return DefWindowProc(h,m,k,p);
}
static HWAVEOUT wave;
static const int BLOCK=960,SLOTS=6; // stereo frames per block
static WAVEHDR buffers[SLOTS];static short pcm[SLOTS][BLOCK*2];static int slot;
static napi_value number(napi_env e,double n){napi_value v;napi_create_double(e,n,&v);return v;}
static int arg(napi_env e,napi_value v,int d=0){int x=d;napi_get_value_int32(e,v,&x);return x;}
// open(W,H,hidden,fullscreen,audio)
static napi_value openWin(napi_env e,napi_callback_info i){
 size_t count=5;napi_value a[5];napi_get_cb_info(e,i,&count,a,nullptr,nullptr);
 W=arg(e,a[0]);H=arg(e,a[1]);int hide=arg(e,a[2]),fs=count>3?arg(e,a[3]):0,audio=count>4?arg(e,a[4]):1;
 WNDCLASS wc{};wc.style=CS_OWNDC;wc.hInstance=GetModuleHandle(NULL);wc.lpszClassName=L"NordspurClaude";wc.lpfnWndProc=handle;wc.hCursor=LoadCursor(NULL,IDC_ARROW);
 wc.hIcon=LoadIcon(GetModuleHandle(NULL),MAKEINTRESOURCE(1));RegisterClass(&wc);
 int sw=GetSystemMetrics(0),sh=GetSystemMetrics(1);
 int w=min(W,sw*9/10),h=int((long long)w*H/W);if(h>sh*85/100){h=sh*85/100;w=int((long long)h*W/H);}
 // hide: 0 normal, 1 invisible test window, 2 visible but never activated
 bool ghost=hide==1;RECT r{0,0,w,h};if(ghost)r={0,0,W,H};AdjustWindowRect(&r,WS_OVERLAPPEDWINDOW,FALSE);
 // A test window stays hidden: never activated, never in the taskbar.
 DWORD style=ghost?WS_POPUP:WS_OVERLAPPEDWINDOW,ex=ghost?WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW:hide?WS_EX_NOACTIVATE:0;
 int ww=ghost?W:r.right-r.left,hh=ghost?H:r.bottom-r.top;
 wnd=CreateWindowEx(ex,wc.lpszClassName,L"NORDSPUR   /   30 km",style,ghost?0:(sw-ww)/2,ghost?0:(sh-hh)/2,ww,hh,0,0,wc.hInstance,NULL);
 if(!wnd)return number(e,-1);
 GetWindowRect(wnd,&windowed);
 if(hide==2)ShowWindow(wnd,SW_SHOWNOACTIVATE);
 if(!hide){ShowWindow(wnd,SW_SHOW);if(fs)screenMode(true);}
 if(!audio)return number(e,0);
 WAVEFORMATEX fmt{WAVE_FORMAT_PCM,2,48000,192000,4,16,0};
 if(waveOutOpen(&wave,WAVE_MAPPER,&fmt,0,0,CALLBACK_NULL)!=0){wave=nullptr;return number(e,0);}
 for(int j=0;j<SLOTS;j++){buffers[j].lpData=(char*)pcm[j];buffers[j].dwBufferLength=sizeof(pcm[j]);waveOutPrepareHeader(wave,&buffers[j],sizeof(WAVEHDR));}
 return number(e,1);
}
static napi_value sound(napi_env e,napi_callback_info i){
 if(!wave)return number(e,0);size_t count=1;napi_value a;napi_get_cb_info(e,i,&count,&a,nullptr,nullptr);
 if(count&&!(buffers[slot].dwFlags&WHDR_INQUEUE)){
 void* data;size_t len;if(napi_get_buffer_info(e,a,&data,&len)==napi_ok&&len==sizeof(pcm[0])){memcpy(pcm[slot],data,len);waveOutWrite(wave,&buffers[slot],sizeof(WAVEHDR));slot=(slot+1)%SLOTS;}}
 return number(e,!(buffers[slot].dwFlags&WHDR_INQUEUE));
}
// Splash image through GDI, used only before the swap chain exists.
static napi_value draw(napi_env e,napi_callback_info i){
 size_t count=1;napi_value a;napi_get_cb_info(e,i,&count,&a,nullptr,nullptr);void* data;size_t len;
 if(!shown&&napi_get_buffer_info(e,a,&data,&len)==napi_ok&&len>=4ull*W*H&&!done){
 std::vector<unsigned> px(size_t(W)*H);auto s=(unsigned*)data;for(size_t j=0;j<px.size();j++){unsigned c=s[j];px[j]=(c&0xff00ff00)|((c&255)<<16)|((c>>16)&255);}
 BITMAPINFO b{};b.bmiHeader={sizeof(BITMAPINFOHEADER),W,-H,1,32,BI_RGB};
 auto dc=GetDC(wnd);auto r=viewport();SetStretchBltMode(dc,HALFTONE);
 StretchDIBits(dc,r.left,r.top,r.right-r.left,r.bottom-r.top,0,0,W,H,px.data(),&b,DIB_RGB_COLORS,SRCCOPY);ReleaseDC(wnd,dc);}
 return number(e,done);
}
// The GLES binding owns the ANGLE context. Its libEGL is already loaded in this process,
// so a window surface can be attached to the same context and presented without a readback.
typedef void* P;typedef unsigned B;typedef int I;
static P disp,surf,ctx;
template<class F>static F egl(const char* n){static HMODULE m=GetModuleHandle(L"libEGL.dll");return m?(F)GetProcAddress(m,n):nullptr;}
static napi_value attach(napi_env e,napi_callback_info){
 auto getD=egl<P(*)()>("eglGetCurrentDisplay");if(!getD)return number(e,-1);
 disp=getD();ctx=egl<P(*)()>("eglGetCurrentContext")();if(!disp||!ctx)return number(e,-2);
 I id=0,n=0;egl<B(*)(P,P,I,I*)>("eglQueryContext")(disp,ctx,0x3028,&id);
 I want[]={0x3028,id,0x3038};P cfg=nullptr;egl<B(*)(P,const I*,P*,I,I*)>("eglChooseConfig")(disp,want,&cfg,1,&n);
 if(!n)return number(e,-3);
 I at[]={0x3038};surf=egl<P(*)(P,P,HWND,const I*)>("eglCreateWindowSurface")(disp,cfg,wnd,at);
 if(!surf)return number(e,-(egl<I(*)()>("eglGetError")()));
 if(!egl<B(*)(P,P,P,P)>("eglMakeCurrent")(disp,surf,surf,ctx))return number(e,-4);
 shown=true;return number(e,1);
}
static int interval=-1;
static napi_value present(napi_env e,napi_callback_info i){
 size_t count=1;napi_value a;napi_get_cb_info(e,i,&count,&a,nullptr,nullptr);int v=count?arg(e,a,1):1;
 static auto swap=egl<B(*)(P,P)>("eglSwapBuffers");static auto rate=egl<B(*)(P,I)>("eglSwapInterval");
 if(!surf)return number(e,0);
 if(v!=interval){rate(disp,v);interval=v;}
 return number(e,swap(disp,surf));
}
// [client width, client height, screen width, screen height, focused, fullscreen]
static napi_value info(napi_env e,napi_callback_info){
 RECT r;GetClientRect(wnd,&r);auto dc=GetDC(wnd);int hz=GetDeviceCaps(dc,VREFRESH);ReleaseDC(wnd,dc);double v[]={double(r.right),double(r.bottom),double(GetSystemMetrics(0)),double(GetSystemMetrics(1)),double(GetForegroundWindow()==wnd),double(full),double(hz)};
 napi_value out;napi_create_array_with_length(e,7,&out);for(int j=0;j<7;j++)napi_set_element(e,out,j,number(e,v[j]));return out;
}
static napi_value screen(napi_env e,napi_callback_info){napi_value out;napi_create_array_with_length(e,2,&out);napi_set_element(e,out,0,number(e,GetSystemMetrics(0)));napi_set_element(e,out,1,number(e,GetSystemMetrics(1)));return out;}
static napi_value poll(napi_env e,napi_callback_info){
 MSG m;while(PeekMessage(&m,0,0,0,PM_REMOVE)){TranslateMessage(&m);DispatchMessage(&m);}
 napi_value out;napi_create_array_with_length(e,events.size(),&out);
 for(size_t j=0;j<events.size();j++)napi_set_element(e,out,uint32_t(j),number(e,events[j]));events.clear();return out;
}
static napi_value init(napi_env e,napi_value x){
 SetProcessDPIAware();timeBeginPeriod(1);
 auto add=[&](const char* n,napi_callback f){napi_value fn;napi_create_function(e,n,NAPI_AUTO_LENGTH,f,nullptr,&fn);napi_set_named_property(e,x,n,fn);};
 add("open",openWin);add("draw",draw);add("poll",poll);add("sound",sound);add("attach",attach);add("present",present);add("info",info);add("screen",screen);return x;
}
NAPI_MODULE(platform,init)
