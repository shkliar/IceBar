#pragma once
#include <windows.h>
#include <roapi.h>
#include <winstring.h>
#if __has_include(<new>)
#include <new>
#else
inline void* operator new(size_t,void* p) noexcept { return p; }
#endif
#include <inspectable.h>

// ABI prefixes from the Windows SDK (Windows.UI.Xaml.Media and .Shapes).
// Only the slots used here or preceding one of them are declared. x64 only.
namespace ice {
struct Shape : IInspectable {
    virtual HRESULT get_Fill(IInspectable**) = 0;
    virtual HRESULT put_Fill(IInspectable*) = 0;
};
struct Color { BYTE a,r,g,b; };
struct Acrylic : IInspectable {
    virtual HRESULT get_BackgroundSource(int*) = 0;
    virtual HRESULT put_BackgroundSource(int) = 0;
    virtual HRESULT get_TintColor(Color*) = 0;
    virtual HRESULT put_TintColor(Color) = 0;
    virtual HRESULT get_TintOpacity(double*) = 0;
    virtual HRESULT put_TintOpacity(double) = 0;
};
struct AcrylicFactory : IInspectable {
    virtual HRESULT create(IInspectable*,IInspectable**,Acrylic**) = 0;
};
constexpr IID factoryId = {0x81a32568,0xf6cc,0x4013,{0x83,0x63,0x92,0x8a,0xe2,0x3b,0x7a,0x61}};
struct Tree : IInspectable {
    virtual HRESULT point() = 0;
    virtual HRESULT rect() = 0;
    virtual HRESULT allPoint() = 0;
    virtual HRESULT allRect() = 0;
    virtual HRESULT child() = 0;
    virtual HRESULT count() = 0;
    virtual HRESULT parent(IInspectable*,IInspectable**) = 0;
};
constexpr IID shapeId = {0x786f2b75,0x9aa0,0x454d,{0xae,6,0xa2,0x46,0x6e,0x37,0xc8,0x32}};
constexpr IID brushId = {0x8806a321,0x1e06,0x422c,{0xa1,0xcc,1,0x69,0x65,0x59,0xe0,0x21}};
constexpr IID treeId = {0xe75758c4,0xd25d,0x4b1d,{0x97,0x1f,0x59,0x6f,0x17,0xf1,0x2b,0xaa}};
constexpr IID dependencyId = {0x5c526665,0xf60e,0x4912,{0xaf,0x59,0x5f,0xe0,0x68,0x0f,8,0x9d}};

template<class T=IInspectable> struct Ref {
    T* p=nullptr;
    Ref()=default;
    Ref(const Ref&)=delete;
    ~Ref(){ reset(); }
    T* operator->() const { return p; }
    void reset(T* next=nullptr){ T* old=p; p=next; if(old)old->Release(); }
    T* take(){ T* v=p; p=nullptr; return v; }
    HRESULT query(IUnknown* obj,REFIID id){
        reset();
        return obj ? obj->QueryInterface(id,reinterpret_cast<void**>(&p)) : E_POINTER;
    }
};
struct Name {
    HSTRING value=nullptr;
    explicit Name(PCWSTR name){ WindowsCreateString(name,lstrlenW(name),&value); }
    ~Name(){ WindowsDeleteString(value); }
};

inline bool belongsToTaskbar(IInspectable* element){
    Ref<Tree> tree;
    Name name(L"Windows.UI.Xaml.Media.VisualTreeHelper");
    if(FAILED(RoGetActivationFactory(name.value,treeId,(void**)&tree.p)))return false;
    Ref<> node;
    if(FAILED(node.query(element,dependencyId)))return false;
    for(int n=0; n<32; n++){
        Ref<> parent;
        if(FAILED(tree->parent(node.p,&parent.p))||!parent.p)return false;
        HSTRING type=nullptr;
        if(SUCCEEDED(parent->GetRuntimeClassName(&type))){
            bool match=!wcscmp(WindowsGetStringRawBuffer(type,nullptr),L"Taskbar.TaskbarFrame");
            WindowsDeleteString(type);
            if(match)return true;
        }
        node.reset(parent.take());
    }
    return false;
}

enum Mode : UINT { Normal, Clear, Blur, Tinted };
inline HRESULT makeBrush(UINT mode, Ref<>& result){
    // A default SolidColorBrush is transparent, retaining the hit-test surface.
    Name name(mode==Clear ? L"Windows.UI.Xaml.Media.SolidColorBrush" :
                            L"Windows.UI.Xaml.Media.AcrylicBrush");
    Ref<> instance;
    if(mode==Clear){
        HRESULT hr=RoActivateInstance(name.value,&instance.p);
        return FAILED(hr)?hr:result.query(instance.p,brushId);
    }
    Ref<AcrylicFactory> factory;
    Ref<Acrylic> material;
    HRESULT hr=RoGetActivationFactory(name.value,factoryId,(void**)&factory.p);
    if(SUCCEEDED(hr))hr=factory->create(nullptr,&instance.p,&material.p);
    if(SUCCEEDED(hr))hr=material->put_BackgroundSource(1); // Sample the live backdrop of the taskbar island
    if(SUCCEEDED(hr))hr=material->put_TintColor({255,26,39,55});
    if(SUCCEEDED(hr))hr=material->put_TintOpacity(mode==Blur ? 0.0 : 0.42);
    return FAILED(hr)?hr:result.query(material.p,brushId);
}
}
