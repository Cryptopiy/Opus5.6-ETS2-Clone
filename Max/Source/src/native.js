// Standalone Node/ANGLE platform layer. All canvas drawing uses Skia in-process.
import * as T from 'three'
const C=require('@napi-rs/canvas'),fs=require('node:fs')
const create=()=>C.createCanvas(1,1)
globalThis.document ||= {createElement:create, createElementNS:create}
globalThis.HTMLCanvasElement=C.Canvas
globalThis.HTMLImageElement=C.Image
globalThis.Image=C.Image
globalThis.ImageData=C.ImageData
globalThis.self ||= {cancelAnimationFrame:clearTimeout,requestAnimationFrame:cb=>setTimeout(()=>cb(performance.now()),16)}

// Image.src decodes a byte buffer immediately. Preparing the image synchronously
// keeps textures ready even during a tight frame loop without an event pump.
T.ImageLoader.prototype.load=function(url,success,progress,error){
  url=this.manager.resolveURL((this.path||'')+url)
  let img=new C.Image()
  this.manager.itemStart(url)
  try{
    img.src=fs.readFileSync(url)
    if(!img.width||!img.height) throw new Error('Empty image: '+url)
    success?.(img)
    return img
  }catch(e){
    this.manager.itemError(url)
    if(!error)throw e
    error(e)
  }finally{this.manager.itemEnd(url)}
}

function bytes(source){
  const {width:w,height:h}=source
  if(source.opaqueDisplay && source.data)return source.data()
  let ctx=source.getContext?.('2d')
  if(!ctx){
    ctx=C.createCanvas(w,h).getContext('2d')
    ctx.drawImage(source,0,0)
  }
  const d=ctx.getImageData(0,0,w,h).data
  return new Uint8Array(d.buffer,d.byteOffset,d.byteLength)
}

function context(gl,canvas){
  const ctx={canvas}
  for(let p=gl;p&&p!==Object.prototype;p=Object.getPrototypeOf(p)){
    for(let k of Object.getOwnPropertyNames(p)){
      if(k in ctx)continue
      let value=gl[k]
      ctx[k]=typeof value==='function'?value.bind(gl):value
    }
  }
  // GL reuses integer names after deletion, while Three compares objects by identity and skips
  // "redundant" binds. Unique wrappers give every texture, buffer and vertex array its own identity.
  const id=o=>o==null?null:o.id??o
  for(const kind of ['Texture','Framebuffer','Renderbuffer','Buffer','VertexArray']){
    ctx['create'+kind]=()=>({id:gl['create'+kind]()})
    ctx['delete'+kind]=o=>gl['delete'+kind](id(o))
    if(gl['is'+kind])ctx['is'+kind]=o=>gl['is'+kind](id(o))
  }
  ctx.bindTexture=(t,o)=>gl.bindTexture(t,id(o))
  ctx.bindFramebuffer=(t,o)=>gl.bindFramebuffer(t,id(o))
  ctx.bindRenderbuffer=(t,o)=>gl.bindRenderbuffer(t,id(o))
  ctx.bindBuffer=(t,o)=>gl.bindBuffer(t,id(o))
  ctx.bindBufferBase=(t,i,o)=>gl.bindBufferBase(t,i,id(o))
  ctx.bindBufferRange=(t,i,o,a,b)=>gl.bindBufferRange(t,i,id(o),a,b)
  ctx.bindVertexArray=o=>gl.bindVertexArray(id(o))
  ctx.framebufferTexture2D=(t,a,x,o,l)=>gl.framebufferTexture2D(t,a,x,id(o),l)
  ctx.framebufferTextureLayer=(t,a,o,l,z)=>gl.framebufferTextureLayer(t,a,id(o),l,z)
  ctx.framebufferRenderbuffer=(t,a,x,o)=>gl.framebufferRenderbuffer(t,a,x,id(o))
  // Use typed-array overloads. ANGLE's unpack state handles Y flip and alpha.
  ctx.texSubImage2D=(...a)=>{
    if(a.length===7){
      const [target,l,x,y,format,type,s]=a
      return gl.texSubImage2D(target,l,x,y,s.width,s.height,format,type,bytes(s))
    }
    return gl.texSubImage2D(...a)
  }
  ctx.texImage2D=(...a)=>{
    if(a.length===6){
      const [target,l,internal,format,type,s]=a
      return gl.texImage2D(target,l,internal,s.width,s.height,0,format,type,bytes(s))
    }
    return gl.texImage2D(...a)
  }
  return ctx
}

export function native(width,height){
  const gl=require('node-gles-webgl2').createWebGLRenderingContext({width:16,height:16,majorVersion:3,minorVersion:0})
  const canvas={width,height,style:{},addEventListener(){},removeEventListener(){},setAttribute(){}}
  const ctx=context(gl,canvas)
  canvas.getContext=()=>ctx
  const renderer=new T.WebGLRenderer({canvas,context:ctx})
  const stride=width*4;let raw,top
  // Captures only: the normal frame goes straight to the swap chain.
  function read(target){
    raw??=Buffer.allocUnsafe(stride*height);top??=Buffer.allocUnsafe(stride*height)
    renderer.setRenderTarget(target)
    gl.readPixels(0,0,width,height,gl.RGBA,gl.UNSIGNED_BYTE,raw)
    for(let i=0,j=(height-1)*stride;i<raw.length;i+=stride,j-=stride)raw.copy(top,j,i,i+stride)
    renderer.setRenderTarget(null)
    return top
  }
  return {renderer,read,gl:ctx,dispose(){renderer.dispose();gl.destroy()}}
}
