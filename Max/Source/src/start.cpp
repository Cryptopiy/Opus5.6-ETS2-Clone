#define UNICODE
#include <windows.h>
#include <string>
int WINAPI wWinMain(HINSTANCE,HINSTANCE,LPWSTR args,int){
 wchar_t buf[32768];GetModuleFileName(NULL,buf,32768);std::wstring dir(buf);dir=dir.substr(0,dir.find_last_of(L'\\'))+L"\\engine";
 std::wstring exe=dir+L"\\node.exe",cmd=L"\""+exe+L"\" game.cjs "+args;
 std::wstring temp=dir+L"\\Profile";CreateDirectory(temp.c_str(),NULL);
 SetEnvironmentVariable(L"TEMP",temp.c_str());SetEnvironmentVariable(L"TMP",temp.c_str());
 STARTUPINFO si{sizeof(si)};PROCESS_INFORMATION pi{};
 if(!CreateProcess(exe.c_str(),cmd.data(),0,0,FALSE,CREATE_NO_WINDOW,NULL,dir.c_str(),&si,&pi)){MessageBox(NULL,L"Cannot load engine",L"Nordspur",0);return 1;}
 WaitForSingleObject(pi.hProcess,INFINITE);DWORD c;GetExitCodeProcess(pi.hProcess,&c);CloseHandle(pi.hProcess);CloseHandle(pi.hThread);
 if(c&&!*args)MessageBox(NULL,L"See engine\\run.log",L"Nordspur",0);return (int)c;}
