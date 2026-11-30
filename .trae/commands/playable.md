---
description: 检索 Playable/WebGL 开发约束规则
---

检索 Playable 知识库获取以下功能的约束规则：$ARGUMENTS

执行搜索：
!curl.exe -s -G "http://10.80.30.38:8003/agent/retrieve_text" \
  --data-urlencode "query=$ARGUMENTS" \
  --data-urlencode "mode=auto" \
  --data-urlencode "top_k=5"
