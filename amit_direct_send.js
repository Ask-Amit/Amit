/* amit_direct_send.js  v1.01  (2026-12-19)
 * GLOBAL, reusable: send one file (or any Blob) straight from one person's browser to another's.
 * The file never goes through Amit's servers or database. Amit only introduces the two browsers
 * (small connection messages over a Supabase Realtime broadcast channel, nothing stored).
 * The file itself travels over a WebRTC data channel, which the browsers encrypt (DTLS).
 *
 * Needs: a Supabase client (the page's `db`). Used by AmitLegacy (send a chapter); built so
 * keyboard shortcuts, packets or anything else can use it too.
 *
 *   const h = await AmitSend.send(db, blob, {name, type, onState, onRequest, onProgress, expireMs});
 *       h.link   -> the link to give the receiver (the secret is after the #, never sent to a server)
 *       h.done   -> promise: resolves {ok:true} when the receiver has the whole file
 *       h.cancel()
 *     onRequest(code, who) -> Promise<boolean>   the sender must press Allow; code = 4 digits the receiver also sees
 *   const r = await AmitSend.receive(db, token, {onState, onCode, onMeta, onProgress});
 *     onMeta(meta) -> Promise<sink|null>    sink = {write(ArrayBuffer), close()}; null = memory (returned as r.blob)
 *
 * Honest limits: both people must be online at the same time; the sender keeps the page open; some
 * networks block a direct connection (no relay server is used, so then it fails with a plain message).
 * Public STUN (Google) is used only to learn each side's public address.
 */
(function(){
  'use strict';
  var ICE=[{urls:'stun:stun.l.google.com:19302'}];
  var PIECE=64*1024, HIGH=8*1024*1024, LOW=1*1024*1024;

  function b64url(bytes){var s='';for(var i=0;i<bytes.length;i++)s+=String.fromCharCode(bytes[i]);return btoa(s).replace(/\+/g,'-').replace(/\//g,'_').replace(/=+$/,'');}
  function rnd(n){var a=new Uint8Array(n);crypto.getRandomValues(a);return a;}
  function code4(){return String(1000+(new Uint32Array(crypto.getRandomValues(new Uint32Array(1)))[0]%9000));}
  function sleep(ms){return new Promise(function(r){setTimeout(r,ms);});}

  function signal(db,token,onMsg){
    return new Promise(function(res,rej){
      if(!db||!db.channel){rej(new Error('Amit cannot make the introduction right now (no connection to Amit).'));return;}
      var ch=db.channel('amit-send-'+token,{config:{broadcast:{self:false}}});
      ch.on('broadcast',{event:'m'},function(p){try{onMsg(p.payload);}catch(e){}});
      var settled=false;
      var t=setTimeout(function(){if(!settled){settled=true;rej(new Error('Amit could not make the introduction (timed out).'));}},15000);
      ch.subscribe(function(st){
        if(st==='SUBSCRIBED'&&!settled){settled=true;clearTimeout(t);
          res({send:function(o){return ch.send({type:'broadcast',event:'m',payload:o});},close:function(){try{db.removeChannel(ch);}catch(e){}}});}
        else if((st==='CHANNEL_ERROR'||st==='TIMED_OUT')&&!settled){settled=true;clearTimeout(t);rej(new Error('Amit could not make the introduction.'));}
      });
    });
  }

  function newPc(sig,rid,role){
    var pc=new RTCPeerConnection({iceServers:ICE});
    pc._queue=[];pc._remote=false;
    pc.onicecandidate=function(e){if(e.candidate)sig.send({t:'ice',rid:rid,from:role,c:e.candidate.toJSON?e.candidate.toJSON():e.candidate});};
    return pc;
  }
  function addIce(pc,c){if(pc._remote)pc.addIceCandidate(c).catch(function(){});else pc._queue.push(c);}
  function flushIce(pc){pc._remote=true;pc._queue.splice(0).forEach(function(c){pc.addIceCandidate(c).catch(function(){});});}

  /* ---------------- sender ---------------- */
  async function send(db,blob,opt){
    opt=opt||{};
    var state=opt.onState||function(){};
    var token=b64url(rnd(16));
    var base=opt.base||new URL('../AmitSend/AmitReceive.html',location.href).href;
    var link=base+'#'+token;
    var meta={name:opt.name||blob.name||'file',size:blob.size,type:opt.type||blob.type||'application/octet-stream'};
    var pc=null,dc=null,rid=null,busy=false,over=false,sig=null;
    var finish,fail;
    var done=new Promise(function(a,b){finish=a;fail=b;});
    function end(err,val){if(over)return;over=true;try{if(dc)dc.close();}catch(e){}try{if(pc)pc.close();}catch(e){}try{if(sig)sig.close();}catch(e){}clearTimeout(timer);if(err)fail(err);else finish(val);}
    var timer=setTimeout(function(){end(new Error('The link ran out of time. Make a new one.'));},opt.expireMs||60*60*1000);

    async function onMsg(m){
      if(over||!m)return;
      if(m.t==='hello'){
        if(busy){sig.send({t:'busy',rid:m.rid});return;}
        busy=true;rid=m.rid;
        state('Someone opened your link and sees code '+m.code+'.');
        var ok=true;try{ok=opt.onRequest?await opt.onRequest(m.code,m.who||''):true;}catch(e){ok=false;}
        if(!ok){sig.send({t:'no',rid:rid});busy=false;rid=null;return;}
        pc=newPc(sig,rid,'s');
        dc=pc.createDataChannel('f',{ordered:true});dc.binaryType='arraybuffer';dc.bufferedAmountLowThreshold=LOW;
        dc.onopen=function(){state('Connected directly. Waiting for them to choose where to save…');dc.send(JSON.stringify({t:'meta',meta:meta}));};
        dc.onmessage=function(e){if(typeof e.data!=='string')return;var j;try{j=JSON.parse(e.data);}catch(x){return;}
          if(j.t==='go')stream();else if(j.t==='got'){state('They have it.');end(null,{ok:true});}else if(j.t==='abort')end(new Error('They stopped the transfer.'));};
        pc.onconnectionstatechange=function(){if(over)return;if(pc.connectionState==='failed')end(new Error('A direct connection could not be made (some networks block it).'));
          else if(pc.connectionState==='disconnected'||pc.connectionState==='closed'){if(!done._fin)setTimeout(function(){if(!over&&pc&&pc.connectionState!=='connected')end(new Error('The connection dropped.'));},4000);}};
        var off=await pc.createOffer();await pc.setLocalDescription(off);
        sig.send({t:'offer',rid:rid,sdp:pc.localDescription.sdp});
      }else if(m.t==='answer'&&m.rid===rid&&pc){await pc.setRemoteDescription({type:'answer',sdp:m.sdp});flushIce(pc);}
      else if(m.t==='ice'&&m.rid===rid&&m.from==='r'&&pc){addIce(pc,m.c);}
    }
    async function stream(){
      state('Sending…');var sent=0,prog=opt.onProgress||function(){};
      try{
        for(var off=0;off<blob.size&&!over;off+=1048576){
          var buf=await blob.slice(off,Math.min(off+1048576,blob.size)).arrayBuffer();
          for(var i=0;i<buf.byteLength&&!over;i+=PIECE){
            if(dc.readyState!=='open')throw new Error('The connection dropped.');
            if(dc.bufferedAmount>HIGH)await new Promise(function(r){dc.onbufferedamountlow=function(){dc.onbufferedamountlow=null;r();};});
            dc.send(buf.slice(i,Math.min(i+PIECE,buf.byteLength)));sent=Math.min(off+i+PIECE,blob.size);prog(sent,blob.size);
          }
        }
        if(!over)dc.send(JSON.stringify({t:'done'}));
      }catch(e){end(e);}
    }
    sig=await signal(db,token,onMsg);
    state('Link ready. Waiting for the other person to open it…');
    return{link:link,token:token,done:done,cancel:function(){try{if(dc&&dc.readyState==='open')dc.send(JSON.stringify({t:'abort'}));}catch(e){}end(new Error('Cancelled.'));}};
  }

  /* ---------------- receiver ---------------- */
  async function receive(db,token,opt){
    opt=opt||{};var state=opt.onState||function(){},prog=opt.onProgress||function(){};
    var rid=b64url(rnd(6)),code=code4(),pc=null,sig=null,over=false,gotOffer=false,meta=null,sink=null,mem=[],got=0,hello=null;
    if(opt.onCode)opt.onCode(code);
    return new Promise(async function(resolve,reject){
      function end(err,val){if(over)return;over=true;clearInterval(hello);try{if(pc)pc.close();}catch(e){}setTimeout(function(){try{if(sig)sig.close();}catch(e){}},500);if(err)reject(err);else resolve(val);}
      var overall=setTimeout(function(){end(new Error('Nobody answered. The link may be old, or the sender closed the page.'));},120000);
      async function onMsg(m){
        if(over||!m||m.rid!==rid)return;
        if(m.t==='busy'){end(new Error('That link is already being used by someone else.'));}
        else if(m.t==='no'){end(new Error('The sender did not allow it.'));}
        else if(m.t==='offer'&&!gotOffer){
          gotOffer=true;clearInterval(hello);clearTimeout(overall);state('Connecting directly…');
          pc=newPc(sig,rid,'r');
          pc.ondatachannel=function(e){var dc=e.channel;dc.binaryType='arraybuffer';
            dc.onmessage=async function(ev){
              if(typeof ev.data==='string'){var j;try{j=JSON.parse(ev.data);}catch(x){return;}
                if(j.t==='meta'){meta=j.meta;try{sink=opt.onMeta?await opt.onMeta(meta):null;}catch(x){dc.send(JSON.stringify({t:'abort'}));end(new Error('Saving was cancelled.'));return;}
                  state('Receiving…');dc.send(JSON.stringify({t:'go'}));}
                else if(j.t==='done'){try{if(sink){await sink.close();}}catch(x){end(x);return;}
                  var blob=sink?null:new Blob(mem,{type:meta.type});
                  if(got!==meta.size){dc.send(JSON.stringify({t:'abort'}));end(new Error('The file arrived incomplete.'));return;}
                  dc.send(JSON.stringify({t:'got'}));end(null,{ok:true,meta:meta,blob:blob});}
                else if(j.t==='abort')end(new Error('The sender stopped the transfer.'));
              }else{got+=ev.data.byteLength;if(sink)await sink.write(ev.data);else mem.push(ev.data);prog(got,meta?meta.size:0);}
            };};
          pc.onconnectionstatechange=function(){if(pc.connectionState==='failed')end(new Error('A direct connection could not be made (some networks block it).'));};
          await pc.setRemoteDescription({type:'offer',sdp:m.sdp});flushIce(pc);
          var ans=await pc.createAnswer();await pc.setLocalDescription(ans);sig.send({t:'answer',rid:rid,sdp:pc.localDescription.sdp});
        }else if(m.t==='ice'&&m.from==='s'&&pc){addIce(pc,m.c);}
      }
      try{sig=await signal(db,token,onMsg);}catch(e){clearTimeout(overall);end(e);return;}
      state('Asking the sender…');
      var sayHello=function(){if(!gotOffer&&!over)sig.send({t:'hello',rid:rid,code:code,who:String(opt.who||'').slice(0,60)});};
      sayHello();hello=setInterval(sayHello,2500);
    });
  }

  window.AmitSend={send:send,receive:receive,version:'1.01'};
})();
