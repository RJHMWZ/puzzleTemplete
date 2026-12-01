var Deserializers = {}
Deserializers["UnityEngine.JointSpring"] = function (request, data, root) {
  var i328 = root || request.c( 'UnityEngine.JointSpring' )
  var i329 = data
  i328.spring = i329[0]
  i328.damper = i329[1]
  i328.targetPosition = i329[2]
  return i328
}

Deserializers["UnityEngine.JointMotor"] = function (request, data, root) {
  var i330 = root || request.c( 'UnityEngine.JointMotor' )
  var i331 = data
  i330.m_TargetVelocity = i331[0]
  i330.m_Force = i331[1]
  i330.m_FreeSpin = i331[2]
  return i330
}

Deserializers["UnityEngine.JointLimits"] = function (request, data, root) {
  var i332 = root || request.c( 'UnityEngine.JointLimits' )
  var i333 = data
  i332.m_Min = i333[0]
  i332.m_Max = i333[1]
  i332.m_Bounciness = i333[2]
  i332.m_BounceMinVelocity = i333[3]
  i332.m_ContactDistance = i333[4]
  i332.minBounce = i333[5]
  i332.maxBounce = i333[6]
  return i332
}

Deserializers["UnityEngine.JointDrive"] = function (request, data, root) {
  var i334 = root || request.c( 'UnityEngine.JointDrive' )
  var i335 = data
  i334.m_PositionSpring = i335[0]
  i334.m_PositionDamper = i335[1]
  i334.m_MaximumForce = i335[2]
  i334.m_UseAcceleration = i335[3]
  return i334
}

Deserializers["UnityEngine.SoftJointLimitSpring"] = function (request, data, root) {
  var i336 = root || request.c( 'UnityEngine.SoftJointLimitSpring' )
  var i337 = data
  i336.m_Spring = i337[0]
  i336.m_Damper = i337[1]
  return i336
}

Deserializers["UnityEngine.SoftJointLimit"] = function (request, data, root) {
  var i338 = root || request.c( 'UnityEngine.SoftJointLimit' )
  var i339 = data
  i338.m_Limit = i339[0]
  i338.m_Bounciness = i339[1]
  i338.m_ContactDistance = i339[2]
  return i338
}

Deserializers["UnityEngine.WheelFrictionCurve"] = function (request, data, root) {
  var i340 = root || request.c( 'UnityEngine.WheelFrictionCurve' )
  var i341 = data
  i340.m_ExtremumSlip = i341[0]
  i340.m_ExtremumValue = i341[1]
  i340.m_AsymptoteSlip = i341[2]
  i340.m_AsymptoteValue = i341[3]
  i340.m_Stiffness = i341[4]
  return i340
}

Deserializers["UnityEngine.JointAngleLimits2D"] = function (request, data, root) {
  var i342 = root || request.c( 'UnityEngine.JointAngleLimits2D' )
  var i343 = data
  i342.m_LowerAngle = i343[0]
  i342.m_UpperAngle = i343[1]
  return i342
}

Deserializers["UnityEngine.JointMotor2D"] = function (request, data, root) {
  var i344 = root || request.c( 'UnityEngine.JointMotor2D' )
  var i345 = data
  i344.m_MotorSpeed = i345[0]
  i344.m_MaximumMotorTorque = i345[1]
  return i344
}

Deserializers["UnityEngine.JointSuspension2D"] = function (request, data, root) {
  var i346 = root || request.c( 'UnityEngine.JointSuspension2D' )
  var i347 = data
  i346.m_DampingRatio = i347[0]
  i346.m_Frequency = i347[1]
  i346.m_Angle = i347[2]
  return i346
}

Deserializers["UnityEngine.JointTranslationLimits2D"] = function (request, data, root) {
  var i348 = root || request.c( 'UnityEngine.JointTranslationLimits2D' )
  var i349 = data
  i348.m_LowerTranslation = i349[0]
  i348.m_UpperTranslation = i349[1]
  return i348
}

Deserializers["Luna.Unity.DTO.UnityEngine.Textures.Texture2D"] = function (request, data, root) {
  var i350 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Textures.Texture2D' )
  var i351 = data
  i350.name = i351[0]
  i350.width = i351[1]
  i350.height = i351[2]
  i350.mipmapCount = i351[3]
  i350.anisoLevel = i351[4]
  i350.filterMode = i351[5]
  i350.hdr = !!i351[6]
  i350.format = i351[7]
  i350.wrapMode = i351[8]
  i350.alphaIsTransparency = !!i351[9]
  i350.alphaSource = i351[10]
  i350.graphicsFormat = i351[11]
  i350.sRGBTexture = !!i351[12]
  i350.desiredColorSpace = i351[13]
  i350.wrapU = i351[14]
  i350.wrapV = i351[15]
  return i350
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material"] = function (request, data, root) {
  var i352 = root || new pc.UnityMaterial()
  var i353 = data
  i352.name = i353[0]
  request.r(i353[1], i353[2], 0, i352, 'shader')
  i352.renderQueue = i353[3]
  i352.enableInstancing = !!i353[4]
  var i355 = i353[5]
  var i354 = []
  for(var i = 0; i < i355.length; i += 1) {
    i354.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter', i355[i + 0]) );
  }
  i352.floatParameters = i354
  var i357 = i353[6]
  var i356 = []
  for(var i = 0; i < i357.length; i += 1) {
    i356.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter', i357[i + 0]) );
  }
  i352.colorParameters = i356
  var i359 = i353[7]
  var i358 = []
  for(var i = 0; i < i359.length; i += 1) {
    i358.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter', i359[i + 0]) );
  }
  i352.vectorParameters = i358
  var i361 = i353[8]
  var i360 = []
  for(var i = 0; i < i361.length; i += 1) {
    i360.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter', i361[i + 0]) );
  }
  i352.textureParameters = i360
  var i363 = i353[9]
  var i362 = []
  for(var i = 0; i < i363.length; i += 1) {
    i362.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag', i363[i + 0]) );
  }
  i352.materialFlags = i362
  return i352
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter"] = function (request, data, root) {
  var i366 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter' )
  var i367 = data
  i366.name = i367[0]
  i366.value = i367[1]
  return i366
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter"] = function (request, data, root) {
  var i370 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter' )
  var i371 = data
  i370.name = i371[0]
  i370.value = new pc.Color(i371[1], i371[2], i371[3], i371[4])
  return i370
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter"] = function (request, data, root) {
  var i374 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter' )
  var i375 = data
  i374.name = i375[0]
  i374.value = new pc.Vec4( i375[1], i375[2], i375[3], i375[4] )
  return i374
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter"] = function (request, data, root) {
  var i378 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter' )
  var i379 = data
  i378.name = i379[0]
  request.r(i379[1], i379[2], 0, i378, 'value')
  return i378
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag"] = function (request, data, root) {
  var i382 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag' )
  var i383 = data
  i382.name = i383[0]
  i382.enabled = !!i383[1]
  return i382
}

Deserializers["Luna.Unity.DTO.UnityEngine.Scene.Scene"] = function (request, data, root) {
  var i384 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Scene.Scene' )
  var i385 = data
  i384.name = i385[0]
  i384.index = i385[1]
  i384.startup = !!i385[2]
  return i384
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.Camera"] = function (request, data, root) {
  var i386 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.Camera' )
  var i387 = data
  i386.aspect = i387[0]
  i386.orthographic = !!i387[1]
  i386.orthographicSize = i387[2]
  i386.backgroundColor = new pc.Color(i387[3], i387[4], i387[5], i387[6])
  i386.nearClipPlane = i387[7]
  i386.farClipPlane = i387[8]
  i386.fieldOfView = i387[9]
  i386.depth = i387[10]
  i386.clearFlags = i387[11]
  i386.cullingMask = i387[12]
  i386.rect = i387[13]
  request.r(i387[14], i387[15], 0, i386, 'targetTexture')
  i386.usePhysicalProperties = !!i387[16]
  i386.focalLength = i387[17]
  i386.sensorSize = new pc.Vec2( i387[18], i387[19] )
  i386.lensShift = new pc.Vec2( i387[20], i387[21] )
  i386.gateFit = i387[22]
  i386.commandBufferCount = i387[23]
  i386.cameraType = i387[24]
  i386.enabled = !!i387[25]
  return i386
}

Deserializers["Luna.Unity.DTO.UnityEngine.Scene.GameObject"] = function (request, data, root) {
  var i388 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Scene.GameObject' )
  var i389 = data
  i388.name = i389[0]
  i388.tagId = i389[1]
  i388.enabled = !!i389[2]
  i388.isStatic = !!i389[3]
  i388.layer = i389[4]
  return i388
}

Deserializers["ChristmasBlockBlast.GameFlowController"] = function (request, data, root) {
  var i390 = root || request.c( 'ChristmasBlockBlast.GameFlowController' )
  var i391 = data
  request.r(i391[0], i391[1], 0, i390, 'Config')
  request.r(i391[2], i391[3], 0, i390, 'Art')
  return i390
}

Deserializers["ChristmasBlockBlast.GameUIController"] = function (request, data, root) {
  var i392 = root || request.c( 'ChristmasBlockBlast.GameUIController' )
  var i393 = data
  request.r(i393[0], i393[1], 0, i392, 'sceneRoot')
  request.r(i393[2], i393[3], 0, i392, 'boardRoot')
  var i395 = i393[4]
  var i394 = []
  for(var i = 0; i < i395.length; i += 2) {
  request.r(i395[i + 0], i395[i + 1], 2, i394, '')
  }
  i392.slots = i394
  request.r(i393[5], i393[6], 0, i392, 'background')
  request.r(i393[7], i393[8], 0, i392, 'cat')
  request.r(i393[9], i393[10], 0, i392, 'warehouse')
  request.r(i393[11], i393[12], 0, i392, 'targets')
  request.r(i393[13], i393[14], 0, i392, 'tray')
  request.r(i393[15], i393[16], 0, i392, 'overlay')
  request.r(i393[17], i393[18], 0, i392, 'panel')
  request.r(i393[19], i393[20], 0, i392, 'hand')
  request.r(i393[21], i393[22], 0, i392, 'clock')
  request.r(i393[23], i393[24], 0, i392, 'chatbox')
  request.r(i393[25], i393[26], 0, i392, 'installRoot')
  request.r(i393[27], i393[28], 0, i392, 'installIcon')
  request.r(i393[29], i393[30], 0, i392, 'transients')
  request.r(i393[31], i393[32], 0, i392, 'clockHand')
  request.r(i393[33], i393[34], 0, i392, 'title')
  request.r(i393[35], i393[36], 0, i392, 'hint')
  request.r(i393[37], i393[38], 0, i392, 'scoreRoot')
  request.r(i393[39], i393[40], 0, i392, 'scoreDigits')
  request.r(i393[41], i393[42], 0, i392, 'bestRoot')
  request.r(i393[43], i393[44], 0, i392, 'installLayer')
  request.r(i393[45], i393[46], 0, i392, 'clearHint')
  request.r(i393[47], i393[48], 0, i392, 'guideOutline')
  request.r(i393[49], i393[50], 0, i392, 'successLogo')
  request.r(i393[51], i393[52], 0, i392, 'failureLogo')
  request.r(i393[53], i393[54], 0, i392, 'retry')
  request.r(i393[55], i393[56], 0, i392, 'font')
  return i392
}

Deserializers["ChristmasBlockBlast.AudioController"] = function (request, data, root) {
  var i398 = root || request.c( 'ChristmasBlockBlast.AudioController' )
  var i399 = data
  request.r(i399[0], i399[1], 0, i398, 'Art')
  return i398
}

Deserializers["ChristmasBlockBlast.VFXController"] = function (request, data, root) {
  var i400 = root || request.c( 'ChristmasBlockBlast.VFXController' )
  var i401 = data
  request.r(i401[0], i401[1], 0, i400, 'Art')
  return i400
}

Deserializers["ChristmasBlockBlast.SnowController"] = function (request, data, root) {
  var i402 = root || request.c( 'ChristmasBlockBlast.SnowController' )
  var i403 = data
  return i402
}

Deserializers["ChristmasBlockBlast.ResponsiveLayoutController"] = function (request, data, root) {
  var i404 = root || request.c( 'ChristmasBlockBlast.ResponsiveLayoutController' )
  var i405 = data
  request.r(i405[0], i405[1], 0, i404, 'View')
  return i404
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.RectTransform"] = function (request, data, root) {
  var i406 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.RectTransform' )
  var i407 = data
  i406.pivot = new pc.Vec2( i407[0], i407[1] )
  i406.anchorMin = new pc.Vec2( i407[2], i407[3] )
  i406.anchorMax = new pc.Vec2( i407[4], i407[5] )
  i406.sizeDelta = new pc.Vec2( i407[6], i407[7] )
  i406.anchoredPosition3D = new pc.Vec3( i407[8], i407[9], i407[10] )
  i406.rotation = new pc.Quat(i407[11], i407[12], i407[13], i407[14])
  i406.scale = new pc.Vec3( i407[15], i407[16], i407[17] )
  return i406
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.Canvas"] = function (request, data, root) {
  var i408 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.Canvas' )
  var i409 = data
  i408.planeDistance = i409[0]
  i408.referencePixelsPerUnit = i409[1]
  i408.isFallbackOverlay = !!i409[2]
  i408.renderMode = i409[3]
  i408.renderOrder = i409[4]
  i408.sortingLayerName = i409[5]
  i408.sortingOrder = i409[6]
  i408.scaleFactor = i409[7]
  request.r(i409[8], i409[9], 0, i408, 'worldCamera')
  i408.overrideSorting = !!i409[10]
  i408.pixelPerfect = !!i409[11]
  i408.targetDisplay = i409[12]
  i408.overridePixelPerfect = !!i409[13]
  i408.enabled = !!i409[14]
  return i408
}

Deserializers["UnityEngine.UI.GraphicRaycaster"] = function (request, data, root) {
  var i410 = root || request.c( 'UnityEngine.UI.GraphicRaycaster' )
  var i411 = data
  i410.m_IgnoreReversedGraphics = !!i411[0]
  i410.m_BlockingObjects = i411[1]
  i410.m_BlockingMask = UnityEngine.LayerMask.FromIntegerValue( i411[2] )
  return i410
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.CanvasRenderer"] = function (request, data, root) {
  var i412 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.CanvasRenderer' )
  var i413 = data
  i412.cullTransparentMesh = !!i413[0]
  return i412
}

Deserializers["UnityEngine.UI.Image"] = function (request, data, root) {
  var i414 = root || request.c( 'UnityEngine.UI.Image' )
  var i415 = data
  request.r(i415[0], i415[1], 0, i414, 'm_Sprite')
  i414.m_Type = i415[2]
  i414.m_PreserveAspect = !!i415[3]
  i414.m_FillCenter = !!i415[4]
  i414.m_FillMethod = i415[5]
  i414.m_FillAmount = i415[6]
  i414.m_FillClockwise = !!i415[7]
  i414.m_FillOrigin = i415[8]
  i414.m_UseSpriteMesh = !!i415[9]
  i414.m_PixelsPerUnitMultiplier = i415[10]
  request.r(i415[11], i415[12], 0, i414, 'm_Material')
  i414.m_Maskable = !!i415[13]
  i414.m_Color = new pc.Color(i415[14], i415[15], i415[16], i415[17])
  i414.m_RaycastTarget = !!i415[18]
  i414.m_RaycastPadding = new pc.Vec4( i415[19], i415[20], i415[21], i415[22] )
  return i414
}

Deserializers["ChristmasBlockBlast.RoundedRectGraphic"] = function (request, data, root) {
  var i416 = root || request.c( 'ChristmasBlockBlast.RoundedRectGraphic' )
  var i417 = data
  i416.Radius = i417[0]
  i416.BorderWidth = i417[1]
  i416.BorderColor = new pc.Color(i417[2], i417[3], i417[4], i417[5])
  request.r(i417[6], i417[7], 0, i416, 'm_Material')
  i416.m_Maskable = !!i417[8]
  i416.m_Color = new pc.Color(i417[9], i417[10], i417[11], i417[12])
  i416.m_RaycastTarget = !!i417[13]
  i416.m_RaycastPadding = new pc.Vec4( i417[14], i417[15], i417[16], i417[17] )
  return i416
}

Deserializers["ChristmasBlockBlast.ClearHintGraphic"] = function (request, data, root) {
  var i418 = root || request.c( 'ChristmasBlockBlast.ClearHintGraphic' )
  var i419 = data
  request.r(i419[0], i419[1], 0, i418, 'm_Material')
  i418.m_Maskable = !!i419[2]
  i418.m_Color = new pc.Color(i419[3], i419[4], i419[5], i419[6])
  i418.m_RaycastTarget = !!i419[7]
  i418.m_RaycastPadding = new pc.Vec4( i419[8], i419[9], i419[10], i419[11] )
  return i418
}

Deserializers["ChristmasBlockBlast.GuideOutlineGraphic"] = function (request, data, root) {
  var i420 = root || request.c( 'ChristmasBlockBlast.GuideOutlineGraphic' )
  var i421 = data
  request.r(i421[0], i421[1], 0, i420, 'm_Material')
  i420.m_Maskable = !!i421[2]
  i420.m_Color = new pc.Color(i421[3], i421[4], i421[5], i421[6])
  i420.m_RaycastTarget = !!i421[7]
  i420.m_RaycastPadding = new pc.Vec4( i421[8], i421[9], i421[10], i421[11] )
  return i420
}

Deserializers["UnityEngine.UI.Text"] = function (request, data, root) {
  var i422 = root || request.c( 'UnityEngine.UI.Text' )
  var i423 = data
  i422.m_FontData = request.d('UnityEngine.UI.FontData', i423[0], i422.m_FontData)
  i422.m_Text = i423[1]
  request.r(i423[2], i423[3], 0, i422, 'm_Material')
  i422.m_Maskable = !!i423[4]
  i422.m_Color = new pc.Color(i423[5], i423[6], i423[7], i423[8])
  i422.m_RaycastTarget = !!i423[9]
  i422.m_RaycastPadding = new pc.Vec4( i423[10], i423[11], i423[12], i423[13] )
  return i422
}

Deserializers["UnityEngine.UI.FontData"] = function (request, data, root) {
  var i424 = root || request.c( 'UnityEngine.UI.FontData' )
  var i425 = data
  request.r(i425[0], i425[1], 0, i424, 'm_Font')
  i424.m_FontSize = i425[2]
  i424.m_FontStyle = i425[3]
  i424.m_BestFit = !!i425[4]
  i424.m_MinSize = i425[5]
  i424.m_MaxSize = i425[6]
  i424.m_Alignment = i425[7]
  i424.m_AlignByGeometry = !!i425[8]
  i424.m_RichText = !!i425[9]
  i424.m_HorizontalOverflow = i425[10]
  i424.m_VerticalOverflow = i425[11]
  i424.m_LineSpacing = i425[12]
  return i424
}

Deserializers["ChristmasBlockBlast.PieceDragController"] = function (request, data, root) {
  var i426 = root || request.c( 'ChristmasBlockBlast.PieceDragController' )
  var i427 = data
  request.r(i427[0], i427[1], 0, i426, 'View')
  i426.Slot = i427[2]
  return i426
}

Deserializers["UnityEngine.UI.Button"] = function (request, data, root) {
  var i428 = root || request.c( 'UnityEngine.UI.Button' )
  var i429 = data
  i428.m_OnClick = request.d('UnityEngine.UI.Button+ButtonClickedEvent', i429[0], i428.m_OnClick)
  i428.m_Navigation = request.d('UnityEngine.UI.Navigation', i429[1], i428.m_Navigation)
  i428.m_Transition = i429[2]
  i428.m_Colors = request.d('UnityEngine.UI.ColorBlock', i429[3], i428.m_Colors)
  i428.m_SpriteState = request.d('UnityEngine.UI.SpriteState', i429[4], i428.m_SpriteState)
  i428.m_AnimationTriggers = request.d('UnityEngine.UI.AnimationTriggers', i429[5], i428.m_AnimationTriggers)
  i428.m_Interactable = !!i429[6]
  request.r(i429[7], i429[8], 0, i428, 'm_TargetGraphic')
  return i428
}

Deserializers["UnityEngine.UI.Button+ButtonClickedEvent"] = function (request, data, root) {
  var i430 = root || request.c( 'UnityEngine.UI.Button+ButtonClickedEvent' )
  var i431 = data
  i430.m_PersistentCalls = request.d('UnityEngine.Events.PersistentCallGroup', i431[0], i430.m_PersistentCalls)
  return i430
}

Deserializers["UnityEngine.Events.PersistentCallGroup"] = function (request, data, root) {
  var i432 = root || request.c( 'UnityEngine.Events.PersistentCallGroup' )
  var i433 = data
  var i435 = i433[0]
  var i434 = new (System.Collections.Generic.List$1(Bridge.ns('UnityEngine.Events.PersistentCall')))
  for(var i = 0; i < i435.length; i += 1) {
    i434.add(request.d('UnityEngine.Events.PersistentCall', i435[i + 0]));
  }
  i432.m_Calls = i434
  return i432
}

Deserializers["UnityEngine.Events.PersistentCall"] = function (request, data, root) {
  var i438 = root || request.c( 'UnityEngine.Events.PersistentCall' )
  var i439 = data
  request.r(i439[0], i439[1], 0, i438, 'm_Target')
  i438.m_TargetAssemblyTypeName = i439[2]
  i438.m_MethodName = i439[3]
  i438.m_Mode = i439[4]
  i438.m_Arguments = request.d('UnityEngine.Events.ArgumentCache', i439[5], i438.m_Arguments)
  i438.m_CallState = i439[6]
  return i438
}

Deserializers["UnityEngine.UI.Navigation"] = function (request, data, root) {
  var i440 = root || request.c( 'UnityEngine.UI.Navigation' )
  var i441 = data
  i440.m_Mode = i441[0]
  i440.m_WrapAround = !!i441[1]
  request.r(i441[2], i441[3], 0, i440, 'm_SelectOnUp')
  request.r(i441[4], i441[5], 0, i440, 'm_SelectOnDown')
  request.r(i441[6], i441[7], 0, i440, 'm_SelectOnLeft')
  request.r(i441[8], i441[9], 0, i440, 'm_SelectOnRight')
  return i440
}

Deserializers["UnityEngine.UI.ColorBlock"] = function (request, data, root) {
  var i442 = root || request.c( 'UnityEngine.UI.ColorBlock' )
  var i443 = data
  i442.m_NormalColor = new pc.Color(i443[0], i443[1], i443[2], i443[3])
  i442.m_HighlightedColor = new pc.Color(i443[4], i443[5], i443[6], i443[7])
  i442.m_PressedColor = new pc.Color(i443[8], i443[9], i443[10], i443[11])
  i442.m_SelectedColor = new pc.Color(i443[12], i443[13], i443[14], i443[15])
  i442.m_DisabledColor = new pc.Color(i443[16], i443[17], i443[18], i443[19])
  i442.m_ColorMultiplier = i443[20]
  i442.m_FadeDuration = i443[21]
  return i442
}

Deserializers["UnityEngine.UI.SpriteState"] = function (request, data, root) {
  var i444 = root || request.c( 'UnityEngine.UI.SpriteState' )
  var i445 = data
  request.r(i445[0], i445[1], 0, i444, 'm_HighlightedSprite')
  request.r(i445[2], i445[3], 0, i444, 'm_PressedSprite')
  request.r(i445[4], i445[5], 0, i444, 'm_SelectedSprite')
  request.r(i445[6], i445[7], 0, i444, 'm_DisabledSprite')
  return i444
}

Deserializers["UnityEngine.UI.AnimationTriggers"] = function (request, data, root) {
  var i446 = root || request.c( 'UnityEngine.UI.AnimationTriggers' )
  var i447 = data
  i446.m_NormalTrigger = i447[0]
  i446.m_HighlightedTrigger = i447[1]
  i446.m_PressedTrigger = i447[2]
  i446.m_SelectedTrigger = i447[3]
  i446.m_DisabledTrigger = i447[4]
  return i446
}

Deserializers["UnityEngine.EventSystems.EventSystem"] = function (request, data, root) {
  var i448 = root || request.c( 'UnityEngine.EventSystems.EventSystem' )
  var i449 = data
  request.r(i449[0], i449[1], 0, i448, 'm_FirstSelected')
  i448.m_sendNavigationEvents = !!i449[2]
  i448.m_DragThreshold = i449[3]
  return i448
}

Deserializers["UnityEngine.EventSystems.StandaloneInputModule"] = function (request, data, root) {
  var i450 = root || request.c( 'UnityEngine.EventSystems.StandaloneInputModule' )
  var i451 = data
  i450.m_HorizontalAxis = i451[0]
  i450.m_VerticalAxis = i451[1]
  i450.m_SubmitButton = i451[2]
  i450.m_CancelButton = i451[3]
  i450.m_InputActionsPerSecond = i451[4]
  i450.m_RepeatDelay = i451[5]
  i450.m_ForceModuleActive = !!i451[6]
  i450.m_SendPointerHoverToParent = !!i451[7]
  return i450
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.RenderSettings"] = function (request, data, root) {
  var i452 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.RenderSettings' )
  var i453 = data
  i452.ambientIntensity = i453[0]
  i452.reflectionIntensity = i453[1]
  i452.ambientMode = i453[2]
  i452.ambientLight = new pc.Color(i453[3], i453[4], i453[5], i453[6])
  i452.ambientSkyColor = new pc.Color(i453[7], i453[8], i453[9], i453[10])
  i452.ambientGroundColor = new pc.Color(i453[11], i453[12], i453[13], i453[14])
  i452.ambientEquatorColor = new pc.Color(i453[15], i453[16], i453[17], i453[18])
  i452.fogColor = new pc.Color(i453[19], i453[20], i453[21], i453[22])
  i452.fogEndDistance = i453[23]
  i452.fogStartDistance = i453[24]
  i452.fogDensity = i453[25]
  i452.fog = !!i453[26]
  request.r(i453[27], i453[28], 0, i452, 'skybox')
  i452.fogMode = i453[29]
  var i455 = i453[30]
  var i454 = []
  for(var i = 0; i < i455.length; i += 1) {
    i454.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap', i455[i + 0]) );
  }
  i452.lightmaps = i454
  i452.lightProbes = request.d('Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+LightProbes', i453[31], i452.lightProbes)
  i452.lightmapsMode = i453[32]
  i452.mixedBakeMode = i453[33]
  i452.environmentLightingMode = i453[34]
  i452.ambientProbe = new pc.SphericalHarmonicsL2(i453[35])
  i452.referenceAmbientProbe = new pc.SphericalHarmonicsL2(i453[36])
  i452.useReferenceAmbientProbe = !!i453[37]
  request.r(i453[38], i453[39], 0, i452, 'customReflection')
  request.r(i453[40], i453[41], 0, i452, 'defaultReflection')
  i452.defaultReflectionMode = i453[42]
  i452.defaultReflectionResolution = i453[43]
  i452.sunLightObjectId = i453[44]
  i452.pixelLightCount = i453[45]
  i452.defaultReflectionHDR = !!i453[46]
  i452.hasLightDataAsset = !!i453[47]
  i452.hasManualGenerate = !!i453[48]
  return i452
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap"] = function (request, data, root) {
  var i458 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap' )
  var i459 = data
  request.r(i459[0], i459[1], 0, i458, 'lightmapColor')
  request.r(i459[2], i459[3], 0, i458, 'lightmapDirection')
  request.r(i459[4], i459[5], 0, i458, 'shadowMask')
  return i458
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+LightProbes"] = function (request, data, root) {
  var i460 = root || new UnityEngine.LightProbes()
  var i461 = data
  return i460
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader"] = function (request, data, root) {
  var i468 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader' )
  var i469 = data
  var i471 = i469[0]
  var i470 = new (System.Collections.Generic.List$1(Bridge.ns('Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError')))
  for(var i = 0; i < i471.length; i += 1) {
    i470.add(request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError', i471[i + 0]));
  }
  i468.ShaderCompilationErrors = i470
  i468.name = i469[1]
  i468.guid = i469[2]
  var i473 = i469[3]
  var i472 = []
  for(var i = 0; i < i473.length; i += 1) {
    i472.push( i473[i + 0] );
  }
  i468.shaderDefinedKeywords = i472
  var i475 = i469[4]
  var i474 = []
  for(var i = 0; i < i475.length; i += 1) {
    i474.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass', i475[i + 0]) );
  }
  i468.passes = i474
  var i477 = i469[5]
  var i476 = []
  for(var i = 0; i < i477.length; i += 1) {
    i476.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass', i477[i + 0]) );
  }
  i468.usePasses = i476
  var i479 = i469[6]
  var i478 = []
  for(var i = 0; i < i479.length; i += 1) {
    i478.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue', i479[i + 0]) );
  }
  i468.defaultParameterValues = i478
  request.r(i469[7], i469[8], 0, i468, 'unityFallbackShader')
  i468.readDepth = !!i469[9]
  i468.hasDepthOnlyPass = !!i469[10]
  i468.isCreatedByShaderGraph = !!i469[11]
  i468.disableBatching = !!i469[12]
  i468.compiled = !!i469[13]
  return i468
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError"] = function (request, data, root) {
  var i482 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError' )
  var i483 = data
  i482.shaderName = i483[0]
  i482.errorMessage = i483[1]
  return i482
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass"] = function (request, data, root) {
  var i488 = root || new pc.UnityShaderPass()
  var i489 = data
  i488.id = i489[0]
  i488.subShaderIndex = i489[1]
  i488.name = i489[2]
  i488.passType = i489[3]
  i488.grabPassTextureName = i489[4]
  i488.usePass = !!i489[5]
  i488.zTest = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[6], i488.zTest)
  i488.zWrite = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[7], i488.zWrite)
  i488.culling = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[8], i488.culling)
  i488.blending = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending', i489[9], i488.blending)
  i488.alphaBlending = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending', i489[10], i488.alphaBlending)
  i488.colorWriteMask = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[11], i488.colorWriteMask)
  i488.offsetUnits = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[12], i488.offsetUnits)
  i488.offsetFactor = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[13], i488.offsetFactor)
  i488.stencilRef = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[14], i488.stencilRef)
  i488.stencilReadMask = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[15], i488.stencilReadMask)
  i488.stencilWriteMask = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i489[16], i488.stencilWriteMask)
  i488.stencilOp = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp', i489[17], i488.stencilOp)
  i488.stencilOpFront = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp', i489[18], i488.stencilOpFront)
  i488.stencilOpBack = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp', i489[19], i488.stencilOpBack)
  var i491 = i489[20]
  var i490 = []
  for(var i = 0; i < i491.length; i += 1) {
    i490.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag', i491[i + 0]) );
  }
  i488.tags = i490
  var i493 = i489[21]
  var i492 = []
  for(var i = 0; i < i493.length; i += 1) {
    i492.push( i493[i + 0] );
  }
  i488.passDefinedKeywords = i492
  var i495 = i489[22]
  var i494 = []
  for(var i = 0; i < i495.length; i += 1) {
    i494.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup', i495[i + 0]) );
  }
  i488.passDefinedKeywordGroups = i494
  var i497 = i489[23]
  var i496 = []
  for(var i = 0; i < i497.length; i += 1) {
    i496.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant', i497[i + 0]) );
  }
  i488.variants = i496
  var i499 = i489[24]
  var i498 = []
  for(var i = 0; i < i499.length; i += 1) {
    i498.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant', i499[i + 0]) );
  }
  i488.excludedVariants = i498
  i488.hasDepthReader = !!i489[25]
  return i488
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value"] = function (request, data, root) {
  var i500 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value' )
  var i501 = data
  i500.val = i501[0]
  i500.name = i501[1]
  return i500
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending"] = function (request, data, root) {
  var i502 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending' )
  var i503 = data
  i502.src = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i503[0], i502.src)
  i502.dst = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i503[1], i502.dst)
  i502.op = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i503[2], i502.op)
  return i502
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp"] = function (request, data, root) {
  var i504 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp' )
  var i505 = data
  i504.pass = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i505[0], i504.pass)
  i504.fail = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i505[1], i504.fail)
  i504.zFail = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i505[2], i504.zFail)
  i504.comp = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i505[3], i504.comp)
  return i504
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag"] = function (request, data, root) {
  var i508 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag' )
  var i509 = data
  i508.name = i509[0]
  i508.value = i509[1]
  return i508
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup"] = function (request, data, root) {
  var i512 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup' )
  var i513 = data
  var i515 = i513[0]
  var i514 = []
  for(var i = 0; i < i515.length; i += 1) {
    i514.push( i515[i + 0] );
  }
  i512.keywords = i514
  i512.hasDiscard = !!i513[1]
  return i512
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant"] = function (request, data, root) {
  var i518 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant' )
  var i519 = data
  i518.passId = i519[0]
  i518.subShaderIndex = i519[1]
  var i521 = i519[2]
  var i520 = []
  for(var i = 0; i < i521.length; i += 1) {
    i520.push( i521[i + 0] );
  }
  i518.keywords = i520
  i518.vertexProgram = i519[3]
  i518.fragmentProgram = i519[4]
  i518.exportedForWebGl2 = !!i519[5]
  i518.readDepth = !!i519[6]
  return i518
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass"] = function (request, data, root) {
  var i524 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass' )
  var i525 = data
  request.r(i525[0], i525[1], 0, i524, 'shader')
  i524.pass = i525[2]
  return i524
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue"] = function (request, data, root) {
  var i528 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue' )
  var i529 = data
  i528.name = i529[0]
  i528.type = i529[1]
  i528.value = new pc.Vec4( i529[2], i529[3], i529[4], i529[5] )
  i528.textureValue = i529[6]
  i528.shaderPropertyFlag = i529[7]
  return i528
}

Deserializers["Luna.Unity.DTO.UnityEngine.Textures.Sprite"] = function (request, data, root) {
  var i530 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Textures.Sprite' )
  var i531 = data
  i530.name = i531[0]
  request.r(i531[1], i531[2], 0, i530, 'texture')
  i530.aabb = i531[3]
  i530.vertices = i531[4]
  i530.triangles = i531[5]
  i530.textureRect = UnityEngine.Rect.MinMaxRect(i531[6], i531[7], i531[8], i531[9])
  i530.packedRect = UnityEngine.Rect.MinMaxRect(i531[10], i531[11], i531[12], i531[13])
  i530.border = new pc.Vec4( i531[14], i531[15], i531[16], i531[17] )
  i530.transparency = i531[18]
  i530.bounds = i531[19]
  i530.pixelsPerUnit = i531[20]
  i530.textureWidth = i531[21]
  i530.textureHeight = i531[22]
  i530.nativeSize = new pc.Vec2( i531[23], i531[24] )
  i530.pivot = new pc.Vec2( i531[25], i531[26] )
  i530.textureRectOffset = new pc.Vec2( i531[27], i531[28] )
  return i530
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.AudioClip"] = function (request, data, root) {
  var i532 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.AudioClip' )
  var i533 = data
  i532.name = i533[0]
  return i532
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Font"] = function (request, data, root) {
  var i534 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Font' )
  var i535 = data
  i534.name = i535[0]
  i534.ascent = i535[1]
  i534.originalLineHeight = i535[2]
  i534.fontSize = i535[3]
  var i537 = i535[4]
  var i536 = []
  for(var i = 0; i < i537.length; i += 1) {
    i536.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo', i537[i + 0]) );
  }
  i534.characterInfo = i536
  request.r(i535[5], i535[6], 0, i534, 'texture')
  i534.originalFontSize = i535[7]
  return i534
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo"] = function (request, data, root) {
  var i540 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo' )
  var i541 = data
  i540.index = i541[0]
  i540.advance = i541[1]
  i540.bearing = i541[2]
  i540.glyphWidth = i541[3]
  i540.glyphHeight = i541[4]
  i540.minX = i541[5]
  i540.maxX = i541[6]
  i540.minY = i541[7]
  i540.maxY = i541[8]
  i540.uvBottomLeftX = i541[9]
  i540.uvBottomLeftY = i541[10]
  i540.uvBottomRightX = i541[11]
  i540.uvBottomRightY = i541[12]
  i540.uvTopLeftX = i541[13]
  i540.uvTopLeftY = i541[14]
  i540.uvTopRightX = i541[15]
  i540.uvTopRightY = i541[16]
  return i540
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.TextAsset"] = function (request, data, root) {
  var i542 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.TextAsset' )
  var i543 = data
  i542.name = i543[0]
  i542.bytes64 = i543[1]
  i542.data = i543[2]
  return i542
}

Deserializers["ChristmasBlockBlast.ChristmasBlockBlastConfig"] = function (request, data, root) {
  var i544 = root || request.c( 'ChristmasBlockBlast.ChristmasBlockBlastConfig' )
  var i545 = data
  i544.FirstTargetRequiredCount = i545[0]
  i544.SecondTargetRequiredCount = i545[1]
  i544.RandomTargetItems = !!i545[2]
  i544.FirstTargetItem = i545[3]
  i544.SecondTargetItem = i545[4]
  request.r(i545[5], i545[6], 0, i544, 'SuccessLogo')
  return i544
}

Deserializers["ChristmasBlockBlast.ChristmasAssetCatalog"] = function (request, data, root) {
  var i546 = root || request.c( 'ChristmasBlockBlast.ChristmasAssetCatalog' )
  var i547 = data
  var i549 = i547[0]
  var i548 = []
  for(var i = 0; i < i549.length; i += 2) {
  request.r(i549[i + 0], i549[i + 1], 2, i548, '')
  }
  i546.Sprites = i548
  var i551 = i547[1]
  var i550 = []
  for(var i = 0; i < i551.length; i += 2) {
  request.r(i551[i + 0], i551[i + 1], 2, i550, '')
  }
  i546.Sounds = i550
  var i553 = i547[2]
  var i552 = []
  for(var i = 0; i < i553.length; i += 2) {
  request.r(i553[i + 0], i553[i + 1], 2, i552, '')
  }
  i546.Skeletons = i552
  request.r(i547[3], i547[4], 0, i546, 'SpineMaterial')
  request.r(i547[5], i547[6], 0, i546, 'FlowLightMaterial')
  return i546
}

Deserializers["Spine.Unity.SkeletonDataAsset"] = function (request, data, root) {
  var i560 = root || request.c( 'Spine.Unity.SkeletonDataAsset' )
  var i561 = data
  var i563 = i561[0]
  var i562 = []
  for(var i = 0; i < i563.length; i += 2) {
  request.r(i563[i + 0], i563[i + 1], 2, i562, '')
  }
  i560.atlasAssets = i562
  i560.scale = i561[1]
  request.r(i561[2], i561[3], 0, i560, 'skeletonJSON')
  i560.isUpgradingBlendModeMaterials = !!i561[4]
  i560.blendModeMaterials = request.d('Spine.Unity.BlendModeMaterials', i561[5], i560.blendModeMaterials)
  var i565 = i561[6]
  var i564 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.SkeletonDataModifierAsset')))
  for(var i = 0; i < i565.length; i += 2) {
  request.r(i565[i + 0], i565[i + 1], 1, i564, '')
  }
  i560.skeletonDataModifiers = i564
  var i567 = i561[7]
  var i566 = []
  for(var i = 0; i < i567.length; i += 1) {
    i566.push( i567[i + 0] );
  }
  i560.fromAnimation = i566
  var i569 = i561[8]
  var i568 = []
  for(var i = 0; i < i569.length; i += 1) {
    i568.push( i569[i + 0] );
  }
  i560.toAnimation = i568
  i560.duration = i561[9]
  i560.defaultMix = i561[10]
  request.r(i561[11], i561[12], 0, i560, 'controller')
  return i560
}

Deserializers["Spine.Unity.BlendModeMaterials"] = function (request, data, root) {
  var i572 = root || request.c( 'Spine.Unity.BlendModeMaterials' )
  var i573 = data
  i572.applyAdditiveMaterial = !!i573[0]
  var i575 = i573[1]
  var i574 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.BlendModeMaterials+ReplacementMaterial')))
  for(var i = 0; i < i575.length; i += 1) {
    i574.add(request.d('Spine.Unity.BlendModeMaterials+ReplacementMaterial', i575[i + 0]));
  }
  i572.additiveMaterials = i574
  var i577 = i573[2]
  var i576 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.BlendModeMaterials+ReplacementMaterial')))
  for(var i = 0; i < i577.length; i += 1) {
    i576.add(request.d('Spine.Unity.BlendModeMaterials+ReplacementMaterial', i577[i + 0]));
  }
  i572.multiplyMaterials = i576
  var i579 = i573[3]
  var i578 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.BlendModeMaterials+ReplacementMaterial')))
  for(var i = 0; i < i579.length; i += 1) {
    i578.add(request.d('Spine.Unity.BlendModeMaterials+ReplacementMaterial', i579[i + 0]));
  }
  i572.screenMaterials = i578
  i572.requiresBlendModeMaterials = !!i573[4]
  return i572
}

Deserializers["Spine.Unity.BlendModeMaterials+ReplacementMaterial"] = function (request, data, root) {
  var i582 = root || request.c( 'Spine.Unity.BlendModeMaterials+ReplacementMaterial' )
  var i583 = data
  i582.pageName = i583[0]
  request.r(i583[1], i583[2], 0, i582, 'material')
  return i582
}

Deserializers["Spine.Unity.SpineAtlasAsset"] = function (request, data, root) {
  var i586 = root || request.c( 'Spine.Unity.SpineAtlasAsset' )
  var i587 = data
  request.r(i587[0], i587[1], 0, i586, 'atlasFile')
  var i589 = i587[2]
  var i588 = []
  for(var i = 0; i < i589.length; i += 2) {
  request.r(i589[i + 0], i589[i + 1], 2, i588, '')
  }
  i586.materials = i588
  return i586
}

Deserializers["DG.Tweening.Core.DOTweenSettings"] = function (request, data, root) {
  var i592 = root || request.c( 'DG.Tweening.Core.DOTweenSettings' )
  var i593 = data
  i592.useSafeMode = !!i593[0]
  i592.safeModeOptions = request.d('DG.Tweening.Core.DOTweenSettings+SafeModeOptions', i593[1], i592.safeModeOptions)
  i592.timeScale = i593[2]
  i592.unscaledTimeScale = i593[3]
  i592.useSmoothDeltaTime = !!i593[4]
  i592.maxSmoothUnscaledTime = i593[5]
  i592.rewindCallbackMode = i593[6]
  i592.showUnityEditorReport = !!i593[7]
  i592.logBehaviour = i593[8]
  i592.drawGizmos = !!i593[9]
  i592.defaultRecyclable = !!i593[10]
  i592.defaultAutoPlay = i593[11]
  i592.defaultUpdateType = i593[12]
  i592.defaultTimeScaleIndependent = !!i593[13]
  i592.defaultEaseType = i593[14]
  i592.defaultEaseOvershootOrAmplitude = i593[15]
  i592.defaultEasePeriod = i593[16]
  i592.defaultAutoKill = !!i593[17]
  i592.defaultLoopType = i593[18]
  i592.debugMode = !!i593[19]
  i592.debugStoreTargetId = !!i593[20]
  i592.showPreviewPanel = !!i593[21]
  i592.storeSettingsLocation = i593[22]
  i592.modules = request.d('DG.Tweening.Core.DOTweenSettings+ModulesSetup', i593[23], i592.modules)
  i592.createASMDEF = !!i593[24]
  i592.showPlayingTweens = !!i593[25]
  i592.showPausedTweens = !!i593[26]
  return i592
}

Deserializers["DG.Tweening.Core.DOTweenSettings+SafeModeOptions"] = function (request, data, root) {
  var i594 = root || request.c( 'DG.Tweening.Core.DOTweenSettings+SafeModeOptions' )
  var i595 = data
  i594.logBehaviour = i595[0]
  i594.nestedTweenFailureBehaviour = i595[1]
  return i594
}

Deserializers["DG.Tweening.Core.DOTweenSettings+ModulesSetup"] = function (request, data, root) {
  var i596 = root || request.c( 'DG.Tweening.Core.DOTweenSettings+ModulesSetup' )
  var i597 = data
  i596.showPanel = !!i597[0]
  i596.audioEnabled = !!i597[1]
  i596.physicsEnabled = !!i597[2]
  i596.physics2DEnabled = !!i597[3]
  i596.spriteEnabled = !!i597[4]
  i596.uiEnabled = !!i597[5]
  i596.textMeshProEnabled = !!i597[6]
  i596.tk2DEnabled = !!i597[7]
  i596.deAudioEnabled = !!i597[8]
  i596.deUnityExtendedEnabled = !!i597[9]
  i596.epoOutlineEnabled = !!i597[10]
  return i596
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Resources"] = function (request, data, root) {
  var i598 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Resources' )
  var i599 = data
  var i601 = i599[0]
  var i600 = []
  for(var i = 0; i < i601.length; i += 1) {
    i600.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Resources+File', i601[i + 0]) );
  }
  i598.files = i600
  i598.componentToPrefabIds = i599[1]
  return i598
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Resources+File"] = function (request, data, root) {
  var i604 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Resources+File' )
  var i605 = data
  i604.path = i605[0]
  request.r(i605[1], i605[2], 0, i604, 'unityObject')
  return i604
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings"] = function (request, data, root) {
  var i606 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings' )
  var i607 = data
  var i609 = i607[0]
  var i608 = []
  for(var i = 0; i < i609.length; i += 1) {
    i608.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder', i609[i + 0]) );
  }
  i606.scriptsExecutionOrder = i608
  var i611 = i607[1]
  var i610 = []
  for(var i = 0; i < i611.length; i += 1) {
    i610.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer', i611[i + 0]) );
  }
  i606.sortingLayers = i610
  var i613 = i607[2]
  var i612 = []
  for(var i = 0; i < i613.length; i += 1) {
    i612.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer', i613[i + 0]) );
  }
  i606.cullingLayers = i612
  i606.timeSettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings', i607[3], i606.timeSettings)
  i606.physicsSettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings', i607[4], i606.physicsSettings)
  i606.physics2DSettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings', i607[5], i606.physics2DSettings)
  i606.qualitySettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.QualitySettings', i607[6], i606.qualitySettings)
  i606.enableRealtimeShadows = !!i607[7]
  i606.enableAutoInstancing = !!i607[8]
  i606.enableStaticBatching = !!i607[9]
  i606.enableDynamicBatching = !!i607[10]
  i606.lightmapEncodingQuality = i607[11]
  i606.desiredColorSpace = i607[12]
  var i615 = i607[13]
  var i614 = []
  for(var i = 0; i < i615.length; i += 1) {
    i614.push( i615[i + 0] );
  }
  i606.allTags = i614
  return i606
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder"] = function (request, data, root) {
  var i618 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder' )
  var i619 = data
  i618.name = i619[0]
  i618.value = i619[1]
  return i618
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer"] = function (request, data, root) {
  var i622 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer' )
  var i623 = data
  i622.id = i623[0]
  i622.name = i623[1]
  i622.value = i623[2]
  return i622
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer"] = function (request, data, root) {
  var i626 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer' )
  var i627 = data
  i626.id = i627[0]
  i626.name = i627[1]
  return i626
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings"] = function (request, data, root) {
  var i628 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings' )
  var i629 = data
  i628.fixedDeltaTime = i629[0]
  i628.maximumDeltaTime = i629[1]
  i628.timeScale = i629[2]
  i628.maximumParticleTimestep = i629[3]
  return i628
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings"] = function (request, data, root) {
  var i630 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings' )
  var i631 = data
  i630.gravity = new pc.Vec3( i631[0], i631[1], i631[2] )
  i630.defaultSolverIterations = i631[3]
  i630.bounceThreshold = i631[4]
  i630.autoSyncTransforms = !!i631[5]
  i630.autoSimulation = !!i631[6]
  var i633 = i631[7]
  var i632 = []
  for(var i = 0; i < i633.length; i += 1) {
    i632.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask', i633[i + 0]) );
  }
  i630.collisionMatrix = i632
  return i630
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask"] = function (request, data, root) {
  var i636 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask' )
  var i637 = data
  i636.enabled = !!i637[0]
  i636.layerId = i637[1]
  i636.otherLayerId = i637[2]
  return i636
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings"] = function (request, data, root) {
  var i638 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings' )
  var i639 = data
  request.r(i639[0], i639[1], 0, i638, 'material')
  i638.gravity = new pc.Vec2( i639[2], i639[3] )
  i638.positionIterations = i639[4]
  i638.velocityIterations = i639[5]
  i638.velocityThreshold = i639[6]
  i638.maxLinearCorrection = i639[7]
  i638.maxAngularCorrection = i639[8]
  i638.maxTranslationSpeed = i639[9]
  i638.maxRotationSpeed = i639[10]
  i638.baumgarteScale = i639[11]
  i638.baumgarteTOIScale = i639[12]
  i638.timeToSleep = i639[13]
  i638.linearSleepTolerance = i639[14]
  i638.angularSleepTolerance = i639[15]
  i638.defaultContactOffset = i639[16]
  i638.autoSimulation = !!i639[17]
  i638.queriesHitTriggers = !!i639[18]
  i638.queriesStartInColliders = !!i639[19]
  i638.callbacksOnDisable = !!i639[20]
  i638.reuseCollisionCallbacks = !!i639[21]
  i638.autoSyncTransforms = !!i639[22]
  var i641 = i639[23]
  var i640 = []
  for(var i = 0; i < i641.length; i += 1) {
    i640.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask', i641[i + 0]) );
  }
  i638.collisionMatrix = i640
  return i638
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask"] = function (request, data, root) {
  var i644 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask' )
  var i645 = data
  i644.enabled = !!i645[0]
  i644.layerId = i645[1]
  i644.otherLayerId = i645[2]
  return i644
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.QualitySettings"] = function (request, data, root) {
  var i646 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.QualitySettings' )
  var i647 = data
  var i649 = i647[0]
  var i648 = []
  for(var i = 0; i < i649.length; i += 1) {
    i648.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.QualitySettings', i649[i + 0]) );
  }
  i646.qualityLevels = i648
  var i651 = i647[1]
  var i650 = []
  for(var i = 0; i < i651.length; i += 1) {
    i650.push( i651[i + 0] );
  }
  i646.names = i650
  i646.shadows = i647[2]
  i646.anisotropicFiltering = i647[3]
  i646.antiAliasing = i647[4]
  i646.lodBias = i647[5]
  i646.shadowCascades = i647[6]
  i646.shadowDistance = i647[7]
  i646.shadowmaskMode = i647[8]
  i646.shadowProjection = i647[9]
  i646.shadowResolution = i647[10]
  i646.softParticles = !!i647[11]
  i646.softVegetation = !!i647[12]
  i646.activeColorSpace = i647[13]
  i646.desiredColorSpace = i647[14]
  i646.masterTextureLimit = i647[15]
  i646.maxQueuedFrames = i647[16]
  i646.particleRaycastBudget = i647[17]
  i646.pixelLightCount = i647[18]
  i646.realtimeReflectionProbes = !!i647[19]
  i646.shadowCascade2Split = i647[20]
  i646.shadowCascade4Split = new pc.Vec3( i647[21], i647[22], i647[23] )
  i646.streamingMipmapsActive = !!i647[24]
  i646.vSyncCount = i647[25]
  i646.asyncUploadBufferSize = i647[26]
  i646.asyncUploadTimeSlice = i647[27]
  i646.billboardsFaceCameraPosition = !!i647[28]
  i646.shadowNearPlaneOffset = i647[29]
  i646.streamingMipmapsMemoryBudget = i647[30]
  i646.maximumLODLevel = i647[31]
  i646.streamingMipmapsAddAllCameras = !!i647[32]
  i646.streamingMipmapsMaxLevelReduction = i647[33]
  i646.streamingMipmapsRenderersPerFrame = i647[34]
  i646.resolutionScalingFixedDPIFactor = i647[35]
  i646.streamingMipmapsMaxFileIORequests = i647[36]
  i646.currentQualityLevel = i647[37]
  return i646
}

Deserializers["UnityEngine.Events.ArgumentCache"] = function (request, data, root) {
  var i654 = root || request.c( 'UnityEngine.Events.ArgumentCache' )
  var i655 = data
  request.r(i655[0], i655[1], 0, i654, 'm_ObjectArgument')
  i654.m_ObjectArgumentAssemblyTypeName = i655[2]
  i654.m_IntArgument = i655[3]
  i654.m_FloatArgument = i655[4]
  i654.m_StringArgument = i655[5]
  i654.m_BoolArgument = !!i655[6]
  return i654
}

Deserializers.fields = {"Luna.Unity.DTO.UnityEngine.Textures.Texture2D":{"name":0,"width":1,"height":2,"mipmapCount":3,"anisoLevel":4,"filterMode":5,"hdr":6,"format":7,"wrapMode":8,"alphaIsTransparency":9,"alphaSource":10,"graphicsFormat":11,"sRGBTexture":12,"desiredColorSpace":13,"wrapU":14,"wrapV":15},"Luna.Unity.DTO.UnityEngine.Assets.Material":{"name":0,"shader":1,"renderQueue":3,"enableInstancing":4,"floatParameters":5,"colorParameters":6,"vectorParameters":7,"textureParameters":8,"materialFlags":9},"Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag":{"name":0,"enabled":1},"Luna.Unity.DTO.UnityEngine.Scene.Scene":{"name":0,"index":1,"startup":2},"Luna.Unity.DTO.UnityEngine.Components.Camera":{"aspect":0,"orthographic":1,"orthographicSize":2,"backgroundColor":3,"nearClipPlane":7,"farClipPlane":8,"fieldOfView":9,"depth":10,"clearFlags":11,"cullingMask":12,"rect":13,"targetTexture":14,"usePhysicalProperties":16,"focalLength":17,"sensorSize":18,"lensShift":20,"gateFit":22,"commandBufferCount":23,"cameraType":24,"enabled":25},"Luna.Unity.DTO.UnityEngine.Scene.GameObject":{"name":0,"tagId":1,"enabled":2,"isStatic":3,"layer":4},"Luna.Unity.DTO.UnityEngine.Components.RectTransform":{"pivot":0,"anchorMin":2,"anchorMax":4,"sizeDelta":6,"anchoredPosition3D":8,"rotation":11,"scale":15},"Luna.Unity.DTO.UnityEngine.Components.Canvas":{"planeDistance":0,"referencePixelsPerUnit":1,"isFallbackOverlay":2,"renderMode":3,"renderOrder":4,"sortingLayerName":5,"sortingOrder":6,"scaleFactor":7,"worldCamera":8,"overrideSorting":10,"pixelPerfect":11,"targetDisplay":12,"overridePixelPerfect":13,"enabled":14},"Luna.Unity.DTO.UnityEngine.Components.CanvasRenderer":{"cullTransparentMesh":0},"Luna.Unity.DTO.UnityEngine.Assets.RenderSettings":{"ambientIntensity":0,"reflectionIntensity":1,"ambientMode":2,"ambientLight":3,"ambientSkyColor":7,"ambientGroundColor":11,"ambientEquatorColor":15,"fogColor":19,"fogEndDistance":23,"fogStartDistance":24,"fogDensity":25,"fog":26,"skybox":27,"fogMode":29,"lightmaps":30,"lightProbes":31,"lightmapsMode":32,"mixedBakeMode":33,"environmentLightingMode":34,"ambientProbe":35,"referenceAmbientProbe":36,"useReferenceAmbientProbe":37,"customReflection":38,"defaultReflection":40,"defaultReflectionMode":42,"defaultReflectionResolution":43,"sunLightObjectId":44,"pixelLightCount":45,"defaultReflectionHDR":46,"hasLightDataAsset":47,"hasManualGenerate":48},"Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap":{"lightmapColor":0,"lightmapDirection":2,"shadowMask":4},"Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+LightProbes":{"bakedProbes":0,"positions":1,"hullRays":2,"tetrahedra":3,"neighbours":4,"matrices":5},"Luna.Unity.DTO.UnityEngine.Assets.Shader":{"ShaderCompilationErrors":0,"name":1,"guid":2,"shaderDefinedKeywords":3,"passes":4,"usePasses":5,"defaultParameterValues":6,"unityFallbackShader":7,"readDepth":9,"hasDepthOnlyPass":10,"isCreatedByShaderGraph":11,"disableBatching":12,"compiled":13},"Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError":{"shaderName":0,"errorMessage":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass":{"id":0,"subShaderIndex":1,"name":2,"passType":3,"grabPassTextureName":4,"usePass":5,"zTest":6,"zWrite":7,"culling":8,"blending":9,"alphaBlending":10,"colorWriteMask":11,"offsetUnits":12,"offsetFactor":13,"stencilRef":14,"stencilReadMask":15,"stencilWriteMask":16,"stencilOp":17,"stencilOpFront":18,"stencilOpBack":19,"tags":20,"passDefinedKeywords":21,"passDefinedKeywordGroups":22,"variants":23,"excludedVariants":24,"hasDepthReader":25},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value":{"val":0,"name":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending":{"src":0,"dst":1,"op":2},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp":{"pass":0,"fail":1,"zFail":2,"comp":3},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup":{"keywords":0,"hasDiscard":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant":{"passId":0,"subShaderIndex":1,"keywords":2,"vertexProgram":3,"fragmentProgram":4,"exportedForWebGl2":5,"readDepth":6},"Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass":{"shader":0,"pass":2},"Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue":{"name":0,"type":1,"value":2,"textureValue":6,"shaderPropertyFlag":7},"Luna.Unity.DTO.UnityEngine.Textures.Sprite":{"name":0,"texture":1,"aabb":3,"vertices":4,"triangles":5,"textureRect":6,"packedRect":10,"border":14,"transparency":18,"bounds":19,"pixelsPerUnit":20,"textureWidth":21,"textureHeight":22,"nativeSize":23,"pivot":25,"textureRectOffset":27},"Luna.Unity.DTO.UnityEngine.Assets.AudioClip":{"name":0},"Luna.Unity.DTO.UnityEngine.Assets.Font":{"name":0,"ascent":1,"originalLineHeight":2,"fontSize":3,"characterInfo":4,"texture":5,"originalFontSize":7},"Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo":{"index":0,"advance":1,"bearing":2,"glyphWidth":3,"glyphHeight":4,"minX":5,"maxX":6,"minY":7,"maxY":8,"uvBottomLeftX":9,"uvBottomLeftY":10,"uvBottomRightX":11,"uvBottomRightY":12,"uvTopLeftX":13,"uvTopLeftY":14,"uvTopRightX":15,"uvTopRightY":16},"Luna.Unity.DTO.UnityEngine.Assets.TextAsset":{"name":0,"bytes64":1,"data":2},"Luna.Unity.DTO.UnityEngine.Assets.Resources":{"files":0,"componentToPrefabIds":1},"Luna.Unity.DTO.UnityEngine.Assets.Resources+File":{"path":0,"unityObject":1},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings":{"scriptsExecutionOrder":0,"sortingLayers":1,"cullingLayers":2,"timeSettings":3,"physicsSettings":4,"physics2DSettings":5,"qualitySettings":6,"enableRealtimeShadows":7,"enableAutoInstancing":8,"enableStaticBatching":9,"enableDynamicBatching":10,"lightmapEncodingQuality":11,"desiredColorSpace":12,"allTags":13},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer":{"id":0,"name":1,"value":2},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer":{"id":0,"name":1},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings":{"fixedDeltaTime":0,"maximumDeltaTime":1,"timeScale":2,"maximumParticleTimestep":3},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings":{"gravity":0,"defaultSolverIterations":3,"bounceThreshold":4,"autoSyncTransforms":5,"autoSimulation":6,"collisionMatrix":7},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask":{"enabled":0,"layerId":1,"otherLayerId":2},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings":{"material":0,"gravity":2,"positionIterations":4,"velocityIterations":5,"velocityThreshold":6,"maxLinearCorrection":7,"maxAngularCorrection":8,"maxTranslationSpeed":9,"maxRotationSpeed":10,"baumgarteScale":11,"baumgarteTOIScale":12,"timeToSleep":13,"linearSleepTolerance":14,"angularSleepTolerance":15,"defaultContactOffset":16,"autoSimulation":17,"queriesHitTriggers":18,"queriesStartInColliders":19,"callbacksOnDisable":20,"reuseCollisionCallbacks":21,"autoSyncTransforms":22,"collisionMatrix":23},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask":{"enabled":0,"layerId":1,"otherLayerId":2},"Luna.Unity.DTO.UnityEngine.Assets.QualitySettings":{"qualityLevels":0,"names":1,"shadows":2,"anisotropicFiltering":3,"antiAliasing":4,"lodBias":5,"shadowCascades":6,"shadowDistance":7,"shadowmaskMode":8,"shadowProjection":9,"shadowResolution":10,"softParticles":11,"softVegetation":12,"activeColorSpace":13,"desiredColorSpace":14,"masterTextureLimit":15,"maxQueuedFrames":16,"particleRaycastBudget":17,"pixelLightCount":18,"realtimeReflectionProbes":19,"shadowCascade2Split":20,"shadowCascade4Split":21,"streamingMipmapsActive":24,"vSyncCount":25,"asyncUploadBufferSize":26,"asyncUploadTimeSlice":27,"billboardsFaceCameraPosition":28,"shadowNearPlaneOffset":29,"streamingMipmapsMemoryBudget":30,"maximumLODLevel":31,"streamingMipmapsAddAllCameras":32,"streamingMipmapsMaxLevelReduction":33,"streamingMipmapsRenderersPerFrame":34,"resolutionScalingFixedDPIFactor":35,"streamingMipmapsMaxFileIORequests":36,"currentQualityLevel":37}}

Deserializers.requiredComponents = {"35":[36],"37":[36],"38":[36],"39":[36],"40":[36],"41":[36],"42":[43],"44":[2],"45":[46],"47":[46],"48":[46],"49":[46],"50":[46],"51":[46],"52":[46],"53":[54],"55":[54],"56":[54],"57":[54],"58":[54],"59":[54],"60":[54],"61":[54],"62":[54],"63":[54],"64":[54],"65":[54],"66":[54],"67":[2],"68":[69],"70":[71],"72":[71],"19":[9],"73":[10],"74":[75],"76":[75],"77":[78],"12":[22,9],"13":[22,9],"24":[22,9],"79":[80],"81":[82],"83":[80],"84":[9],"85":[9],"21":[19],"10":[22,9],"86":[9],"87":[19],"88":[9],"89":[9],"90":[9],"91":[9],"92":[9],"93":[9],"94":[9],"95":[9],"96":[9],"97":[22,9],"98":[9],"99":[9],"100":[9],"101":[9],"11":[22,9],"102":[9],"103":[27],"104":[27],"28":[27],"105":[27],"106":[2],"107":[2],"108":[109],"110":[2],"111":[9],"75":[112,69],"113":[22,9],"114":[115,112,69],"116":[112,69],"117":[69,112],"118":[46],"119":[54],"120":[121],"122":[123],"124":[9,22],"125":[9],"126":[69,9],"78":[9,22],"127":[9],"128":[22,9],"129":[69],"130":[22,9],"131":[9],"132":[80]}

Deserializers.types = ["UnityEngine.Shader","UnityEngine.Texture2D","UnityEngine.Camera","UnityEngine.AudioListener","UnityEngine.MonoBehaviour","ChristmasBlockBlast.GameFlowController","ChristmasBlockBlast.ChristmasBlockBlastConfig","ChristmasBlockBlast.ChristmasAssetCatalog","ChristmasBlockBlast.GameUIController","UnityEngine.RectTransform","UnityEngine.UI.Image","UnityEngine.UI.Text","ChristmasBlockBlast.ClearHintGraphic","ChristmasBlockBlast.GuideOutlineGraphic","UnityEngine.Font","ChristmasBlockBlast.AudioController","ChristmasBlockBlast.VFXController","ChristmasBlockBlast.SnowController","ChristmasBlockBlast.ResponsiveLayoutController","UnityEngine.Canvas","UnityEngine.EventSystems.UIBehaviour","UnityEngine.UI.GraphicRaycaster","UnityEngine.CanvasRenderer","UnityEngine.Sprite","ChristmasBlockBlast.RoundedRectGraphic","ChristmasBlockBlast.PieceDragController","UnityEngine.UI.Button","UnityEngine.EventSystems.EventSystem","UnityEngine.EventSystems.StandaloneInputModule","UnityEngine.AudioClip","Spine.Unity.SkeletonDataAsset","UnityEngine.Material","Spine.Unity.SpineAtlasAsset","UnityEngine.TextAsset","DG.Tweening.Core.DOTweenSettings","UnityEngine.AudioLowPassFilter","UnityEngine.AudioBehaviour","UnityEngine.AudioHighPassFilter","UnityEngine.AudioReverbFilter","UnityEngine.AudioDistortionFilter","UnityEngine.AudioEchoFilter","UnityEngine.AudioChorusFilter","UnityEngine.Cloth","UnityEngine.SkinnedMeshRenderer","UnityEngine.FlareLayer","UnityEngine.ConstantForce","UnityEngine.Rigidbody","UnityEngine.Joint","UnityEngine.HingeJoint","UnityEngine.SpringJoint","UnityEngine.FixedJoint","UnityEngine.CharacterJoint","UnityEngine.ConfigurableJoint","UnityEngine.CompositeCollider2D","UnityEngine.Rigidbody2D","UnityEngine.Joint2D","UnityEngine.AnchoredJoint2D","UnityEngine.SpringJoint2D","UnityEngine.DistanceJoint2D","UnityEngine.FrictionJoint2D","UnityEngine.HingeJoint2D","UnityEngine.RelativeJoint2D","UnityEngine.SliderJoint2D","UnityEngine.TargetJoint2D","UnityEngine.FixedJoint2D","UnityEngine.WheelJoint2D","UnityEngine.ConstantForce2D","UnityEngine.StreamingController","UnityEngine.TextMesh","UnityEngine.MeshRenderer","UnityEngine.Tilemaps.TilemapRenderer","UnityEngine.Tilemaps.Tilemap","UnityEngine.Tilemaps.TilemapCollider2D","BlurPanel","MechanicPuzzle.Preview.MechanicSpineEffectAdapter","Spine.Unity.SkeletonAnimation","MechanicPuzzle.Preview.MechanicSpinePlayer","BlockPuzzle.Views.StepCountDisplay","TMPro.TextMeshProUGUI","Unity.VisualScripting.SceneVariables","Unity.VisualScripting.Variables","UnityEngine.U2D.Animation.SpriteSkin","UnityEngine.SpriteRenderer","Unity.VisualScripting.ScriptMachine","UnityEngine.UI.Dropdown","UnityEngine.UI.Graphic","UnityEngine.UI.AspectRatioFitter","UnityEngine.UI.CanvasScaler","UnityEngine.UI.ContentSizeFitter","UnityEngine.UI.GridLayoutGroup","UnityEngine.UI.HorizontalLayoutGroup","UnityEngine.UI.HorizontalOrVerticalLayoutGroup","UnityEngine.UI.LayoutElement","UnityEngine.UI.LayoutGroup","UnityEngine.UI.VerticalLayoutGroup","UnityEngine.UI.Mask","UnityEngine.UI.MaskableGraphic","UnityEngine.UI.RawImage","UnityEngine.UI.RectMask2D","UnityEngine.UI.Scrollbar","UnityEngine.UI.ScrollRect","UnityEngine.UI.Slider","UnityEngine.UI.Toggle","UnityEngine.EventSystems.BaseInputModule","UnityEngine.EventSystems.PointerInputModule","UnityEngine.EventSystems.TouchInputModule","UnityEngine.EventSystems.Physics2DRaycaster","UnityEngine.EventSystems.PhysicsRaycaster","UnityEngine.U2D.SpriteShapeController","UnityEngine.U2D.SpriteShapeRenderer","UnityEngine.U2D.PixelPerfectCamera","Spine.Unity.BoneFollowerGraphic","UnityEngine.MeshFilter","Spine.Unity.SkeletonGraphic","Spine.Unity.SkeletonMecanim","UnityEngine.Animator","Spine.Unity.SkeletonRenderer","Spine.Unity.SkeletonPartsRenderer","Spine.Unity.FollowLocationRigidbody","Spine.Unity.FollowLocationRigidbody2D","Spine.Unity.SkeletonUtility","Spine.Unity.ISkeletonAnimation","Spine.Unity.SkeletonUtilityConstraint","Spine.Unity.SkeletonUtilityBone","Coffee.UIExtensions.UIParticle","TMPro.TextContainer","TMPro.TextMeshPro","TMPro.TMP_Dropdown","TMPro.TMP_SelectionCaret","TMPro.TMP_SubMesh","TMPro.TMP_SubMeshUI","TMPro.TMP_Text","Unity.VisualScripting.StateMachine"]

Deserializers.unityVersion = "2022.3.62f2";

Deserializers.productName = "Puzzle Editor";

Deserializers.lunaInitializationTime = "11/30/2026 02:35:21";

Deserializers.lunaDaysRunning = "0.4";

Deserializers.lunaVersion = "7.1.0";

Deserializers.lunaSHA = "cf93782349542fe0b84ad13951a26809f8419628";

Deserializers.creativeName = "newjump_3";

Deserializers.lunaAppID = "35874";

Deserializers.projectId = "a794283d10c216c45816899b41084ad8";

Deserializers.packagesInfo = "com.unity.nuget.newtonsoft-json: 3.2.1\ncom.unity.textmeshpro: 3.0.6\ncom.unity.ugui: 1.0.0";

Deserializers.externalJsLibraries = "";

Deserializers.androidLink = ( typeof window !== "undefined")&&window.$environment.packageConfig.androidLink?window.$environment.packageConfig.androidLink:'Empty';

Deserializers.iosLink = ( typeof window !== "undefined")&&window.$environment.packageConfig.iosLink?window.$environment.packageConfig.iosLink:'Empty';

Deserializers.base64Enabled = "True";

Deserializers.minifyEnabled = "True";

Deserializers.isForceUncompressed = "False";

Deserializers.isAntiAliasingEnabled = "False";

Deserializers.isRuntimeAnalysisEnabledForCode = "True";

Deserializers.runtimeAnalysisExcludedClassesCount = "1968";

Deserializers.runtimeAnalysisExcludedMethodsCount = "6254";

Deserializers.runtimeAnalysisExcludedModules = "physics3d, physics2d";

Deserializers.isRuntimeAnalysisEnabledForShaders = "True";

Deserializers.isRealtimeShadowsEnabled = "True";

Deserializers.isReferenceAmbientProbeBaked = "True";

Deserializers.isLunaCompilerV2Used = "True";

Deserializers.companyName = "DefaultCompany";

Deserializers.buildPlatform = "StandaloneWindows64";

Deserializers.applicationIdentifier = "com.DefaultCompany.2DProject";

Deserializers.disableAntiAliasing = true;

Deserializers.graphicsConstraint = 28;

Deserializers.linearColorSpace = true;

Deserializers.buildID = "01d698f0-eef3-4108-9f7f-9dd99872fe3d";

Deserializers.runtimeInitializeOnLoadInfos = [[["UnityEngine","Experimental","Rendering","ScriptableRuntimeReflectionSystemSettings","ScriptingDirtyReflectionSystemInstance"]],[["DG","Tweening","DOTween","RuntimeOnLoad"],["Coffee","UIParticleInternal","UIExtraCallbacks","InitializeOnLoad"],["Unity","VisualScripting","RuntimeVSUsageUtility","RuntimeInitializeOnLoadBeforeSceneLoad"]],[["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"]],[],[["Coffee","UIParticleInternal","MaterialRepository","Clear"],["Coffee","UIParticleInternal","FrameCache","Clear"],["Spine","Unity","AttachmentTools","AtlasUtilities","Init"]]];

Deserializers.typeNameToIdMap = function(){ var i = 0; return Deserializers.types.reduce( function( res, item ) { res[ item ] = i++; return res; }, {} ) }()

