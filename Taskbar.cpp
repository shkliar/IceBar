// IceBar 2.0 — taskbar-only XAML diagnostics client, Windows 11 x64.
#include "Brush.h"
#include <ocidl.h>
#include <xamlom.h>

namespace ice {
constexpr CLSID clientId={0x81543ac6,0x9031,0x4c7f,{0x96,0x2e,0xa0,0xb8,0xc7,0xc1,0xca,0xe1}};
constexpr wchar_t channel[]=L"IceBar.Brush.2.6";
constexpr UINT styleMessage=WM_APP+721, lostMessage=WM_APP+722;
HINSTANCE module;
void changed(){
    HANDLE signal=OpenEventW(EVENT_MODIFY_STATE,FALSE,L"Local\\IceBar.BrushChanged.2");
    if(signal){SetEvent(signal);CloseHandle(signal);}
}

// One message-only window for each matching shape, created on its XAML thread.
// No cross-thread calls into XAML and no shell procedure subclassing.
struct Surface {
    InstanceHandle id;
    HWND window;
    bool border;
    bool busy;
    Ref<Shape> shape;
    Ref<> saved, applied;
    DWORD owner;
    HANDLE process, wait;
    static void CALLBACK ended(void* data,BOOLEAN){
        Surface* s=(Surface*)data;
        PostMessageW(s->window,lostMessage,s->owner,0);
    }
    void releaseOwner(){
        if(wait)UnregisterWaitEx(wait,INVALID_HANDLE_VALUE);
        wait=nullptr;
        if(process)CloseHandle(process);
        process=nullptr;
        owner=0;
    }
    bool track(DWORD pid){
        if(pid==owner && process && WaitForSingleObject(process,0)==WAIT_TIMEOUT)return true;
        if(owner && WaitForSingleObject(process,0)==WAIT_TIMEOUT)return false;
        releaseOwner();
        process=OpenProcess(SYNCHRONIZE,FALSE,pid);
        if(!process)return false;
        owner=pid;
        if(RegisterWaitForSingleObject(&wait,process,ended,this,INFINITE,WT_EXECUTEONLYONCE))return true;
        releaseOwner();
        return false;
    }
    HRESULT style(UINT mode,DWORD pid){
        if(mode>Tinted)return E_INVALIDARG;
        if(mode==Normal && !applied.p){releaseOwner();return S_OK;}
        Ref<> now;
        HRESULT hr=shape->get_Fill(&now.p);
        if(FAILED(hr))return hr;
        // If Explorer changed the brush independently, preserve its newer choice.
        if(applied.p && now.p!=applied.p){saved.reset();applied.reset();}
        if(mode==Normal){
            if(applied.p)hr=shape->put_Fill(saved.p);
            if(SUCCEEDED(hr)){saved.reset();applied.reset();releaseOwner();}
            return hr;
        }
        Ref<> replacement;
        hr=makeBrush(border ? Clear : mode,replacement);
        if(FAILED(hr))return hr;
        if(!track(pid))return E_ACCESSDENIED;
        hr=shape->put_Fill(replacement.p);
        if(SUCCEEDED(hr)){
            if(!applied.p)saved.reset(now.take());
            applied.reset(replacement.take());
            Ref<> readback;
            if(FAILED(shape->get_Fill(&readback.p)) || readback.p!=applied.p)return E_FAIL;
        }
        return hr;
    }
};
constexpr int limit=64;
Surface* surfaces[limit];
SRWLOCK guard=SRWLOCK_INIT;
LRESULT CALLBACK procedure(HWND h,UINT msg,WPARAM w,LPARAM l){
    if(msg==WM_NCCREATE){
        auto s=(Surface*)((CREATESTRUCTW*)l)->lpCreateParams;
        s->window=h;
        SetWindowLongPtrW(h,GWLP_USERDATA,(LONG_PTR)s);
    }
    auto s=(Surface*)GetWindowLongPtrW(h,GWLP_USERDATA);
    if(s && (msg==styleMessage || msg==lostMessage)){
        if(s->busy)return 0;
        if(msg==lostMessage){
            if(!s->process || w!=s->owner || WaitForSingleObject(s->process,0)!=WAIT_OBJECT_0)return 0;
            w=Normal;
        }
        s->busy=true;
        HRESULT result=s->style((UINT)w,(DWORD)l);
        s->busy=false;
        return SUCCEEDED(result)?(s->border?2:1):result;
    }
    if(msg==WM_CLOSE)return 0;
    return DefWindowProcW(h,msg,w,l);
}
void removeShape(InstanceHandle id){
    Surface* target=nullptr;
    AcquireSRWLockExclusive(&guard);
    for(auto& s:surfaces){
        if(s && s->id==id && GetWindowThreadProcessId(s->window,nullptr)==GetCurrentThreadId() && !s->busy){
            target=s;s=nullptr;break;
        }
    }
    ReleaseSRWLockExclusive(&guard);
    if(!target)return;
    target->busy=true;
    target->style(Normal,0);
    target->releaseOwner();
    DestroyWindow(target->window);
    target->~Surface();
    HeapFree(GetProcessHeap(),0,target);
    changed();
}
void addShape(IXamlDiagnostics* site,InstanceHandle id,bool border){
    Ref<> element;
    if(FAILED(site->GetIInspectableFromHandle(id,&element.p)) || !element.p ||
       !belongsToTaskbar(element.p))return;
    removeShape(id);
    void* storage=HeapAlloc(GetProcessHeap(),HEAP_ZERO_MEMORY,sizeof(Surface));
    if(!storage)return;
    auto s=new(storage) Surface{};
    s->id=id;s->border=border;
    if(SUCCEEDED(s->shape.query(element.p,shapeId))){
        HWND h=CreateWindowExW(0,channel,border?L"Line":L"Fill",0,0,0,0,0,HWND_MESSAGE,nullptr,module,s);
        if(h){
            bool added=false;
            AcquireSRWLockExclusive(&guard);
            for(auto& slot:surfaces)if(!slot){slot=s;added=true;break;}
            ReleaseSRWLockExclusive(&guard);
            if(added){changed();return;}
            DestroyWindow(h);
        }
    }
    s->~Surface();
    HeapFree(GetProcessHeap(),0,storage);
}

// The diagnostics service keeps the client for the lifetime of this shell.
// Static COM identities avoid tearing down an apartment during Explorer shutdown.
struct Client final : IObjectWithSite,IVisualTreeServiceCallback2,IClassFactory {
    IXamlDiagnostics* diagnostics=nullptr;
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID iid,void** out) override {
        if(!out)return E_POINTER;
        *out=nullptr;
        if(iid==IID_IUnknown || iid==IID_IObjectWithSite)*out=static_cast<IObjectWithSite*>(this);
        else if(iid==IID_IClassFactory)*out=static_cast<IClassFactory*>(this);
        else if(iid==__uuidof(IVisualTreeServiceCallback) || iid==__uuidof(IVisualTreeServiceCallback2) || iid==IID_IAgileObject)
            *out=static_cast<IVisualTreeServiceCallback*>(this);
        else return E_NOINTERFACE;
        AddRef();return S_OK;
    }
    ULONG STDMETHODCALLTYPE AddRef() override {return 2;}
    ULONG STDMETHODCALLTYPE Release() override {return 1;}
    HRESULT STDMETHODCALLTYPE LockServer(BOOL) override {return S_OK;}
    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* outer,REFIID iid,void** out) override {
        return outer?CLASS_E_NOAGGREGATION:QueryInterface(iid,out);
    }
    HRESULT STDMETHODCALLTYPE GetSite(REFIID iid,void** out) override {
        return diagnostics ? diagnostics->QueryInterface(iid,out) : E_FAIL;
    }
    static DWORD WINAPI observe(void* data){
        auto self=(Client*)data;
        HRESULT init=RoInitialize(RO_INIT_MULTITHREADED);
        if(SUCCEEDED(init)){
            {
                Ref<IVisualTreeService> service;
                if(SUCCEEDED(service.query(self->diagnostics,__uuidof(IVisualTreeService))))
                    service->AdviseVisualTreeChange(self);
            }
            RoUninitialize();
        }
        changed();return 0;
    }
    HRESULT STDMETHODCALLTYPE SetSite(IUnknown* site) override {
        if(!site || diagnostics)return S_OK;
        WNDCLASSW wc={};
        wc.lpfnWndProc=procedure;wc.hInstance=module;wc.lpszClassName=channel;
        if(!RegisterClassW(&wc) && GetLastError()!=ERROR_CLASS_ALREADY_EXISTS)return E_FAIL;
        HRESULT hr=site->QueryInterface(__uuidof(IXamlDiagnostics),(void**)&diagnostics);
        if(FAILED(hr))return hr;
        if(!QueueUserWorkItem(observe,this,WT_EXECUTEDEFAULT))return E_FAIL;
        return S_OK;
    }
    HRESULT STDMETHODCALLTYPE OnElementStateChanged(InstanceHandle,VisualElementState,LPCWSTR) override {return S_OK;}
    HRESULT STDMETHODCALLTYPE OnVisualTreeChange(ParentChildRelation,VisualElement e,VisualMutationType op) override {
        if(op==Remove)removeShape(e.Handle);
        else if(e.Name && e.Type && !wcscmp(e.Type,L"Windows.UI.Xaml.Shapes.Rectangle")){
            if(!wcscmp(e.Name,L"BackgroundFill"))addShape(diagnostics,e.Handle,false);
            else if(!wcscmp(e.Name,L"BackgroundStroke"))addShape(diagnostics,e.Handle,true);
        }
        SysFreeString(e.SrcInfo.FileName);SysFreeString(e.SrcInfo.Hash);
        SysFreeString(e.Type);SysFreeString(e.Name);
        return S_OK;
    }
};
Client client;
}
extern "C" __declspec(dllexport) HRESULT WINAPI DllGetClassObject(REFCLSID cls,REFIID iid,void** out){
    if(cls!=ice::clientId)return CLASS_E_CLASSNOTAVAILABLE;
    DWORD shell=0;
    GetWindowThreadProcessId(GetShellWindow(),&shell);
    if(!shell || shell!=GetCurrentProcessId())return E_ACCESSDENIED;
    return ice::client.QueryInterface(iid,out);
}
extern "C" __declspec(dllexport) HRESULT WINAPI DllCanUnloadNow(){return S_FALSE;}
BOOL WINAPI DllMain(HINSTANCE h,DWORD reason,LPVOID){
    if(reason==DLL_PROCESS_ATTACH)ice::module=h;
    return TRUE;
}
