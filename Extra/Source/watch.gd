extends Logger
# Собирает ошибки движка и скриптов во время проверки
var list=[]
var guard=Mutex.new()
var engine=0 # служебные сообщения движка о разборе пар «свет и сетка», на картинку не влияют
func _log_error(function,file,line,code,rationale,editor_notify,error_type,script_backtraces):
 guard.lock()
 if "did not unpair geometries" in rationale or "did not unpair geometries" in code:
  engine+=1
  guard.unlock()
  return
 if list.size()<60:list.append("%s:%d %s %s"%[file,line,code,rationale])
 guard.unlock()
