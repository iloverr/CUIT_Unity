extends Node3D

const S = 0.8977594717861237
const SHOTS = [
 [791,69,953,0,-0.28,47,"南门上空"],
 [821,73,604,1.06,-0.443,54,"文博楼与音乐广场"],
 [924.16,20,372.19356,1.1707963,0.014,36,"文博楼顶檐"],
 [935,2.15,556,0.06,0.137,66,"文博楼弯道"],
 [530,2.1,475,0.36,0.145,66,"实训楼林荫道"],
 [747,2.15,688,0.89,0.12,65,"天鹅湖岸"],
 [988,53,882,-0.26,-0.45,49,"公寓屋顶"],
 [706,2.3,386,-1.515,0.128,50,"行政楼"],
 [796,546,1153,-0.147,-0.81,51,"校园鸟瞰"],
 [791,10.6,657,0,0.01,48,"图书馆南面"]
]
@onready var eye:Camera3D=$Camera
@onready var overlay:CanvasLayer=$Overlay
const FIRST_DETAIL=70
const JOINTS=83
const THIRD=91
const FOURTH=102
const SURVEY=110
const ROOFS=117
const SPORTS=122
var detail_index=0
var yaw:=0.0
var pitch:=0.0
var walking:=false
var name_now:=""
var grid:=FileAccess.get_file_as_bytes("res://walk.bin")
var places:Array=JSON.parse_string(FileAccess.get_file_as_string("res://landmarks.json"))
var caption:=Label.new()
var menu:=OptionButton.new()
var check:=false
var looking:=true
var finish_library
var lake_view=preload("res://reflections.gd").new()
var baking=OS.get_cmdline_user_args().has("--bake")
var grounds=preload("res://grounds.gd").new()

func _ready():
 var env=Environment.new()
 env.background_mode=Environment.BG_SKY
 env.sky=Sky.new()
 var sky=ShaderMaterial.new()
 sky.shader=preload("res://atmosphere.gdshader")
 env.sky.sky_material=sky
 env.sky.radiance_size=Sky.RADIANCE_SIZE_256
 env.tonemap_mode=Environment.TONE_MAPPER_ACES
 env.tonemap_exposure=.986
 env.tonemap_white=6.68
 env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
 env.ambient_light_color=Color("#e3edff")
 env.ambient_light_energy=0.491
 env.reflected_light_source=Environment.REFLECTION_SOURCE_SKY
 env.fog_enabled=true
 env.fog_light_color=Color("#bfd7ee")
 env.fog_density=0.000127
 env.fog_sky_affect=0.047
 env.ssao_enabled=true
 env.ssao_radius=.863
 env.ssao_intensity=2.5
 env.ssao_detail=0.83
 env.ssao_light_affect=.36
 env.ssao_horizon=.047
 env.adjustment_enabled=true
 env.adjustment_contrast=1.031
 env.adjustment_saturation=.941
 $World.environment=env
 grounds.name="铺装绿地与河道"
 add_child(grounds)
 grounds.open_textures()
 sky.set_shader_parameter("vapor",grounds.textures.weather)
 finish_library=preload("res://facades.gd").new(grounds,baking)
 grounds.construct()
 var lake=grounds.water.duplicate()
 lake.set_shader_parameter("pool",true)
 var water_count=1
 var leaves_count=0
 var parts=$CampusModel.find_children("*","MeshInstance3D",true,false)
 var surfaces:=0
 var triangles:=0
 check=OS.get_cmdline_user_args().has("--verify")
 for node in parts:
  if str(node.name).begins_with("外围道路") or str(node.name).begins_with("校园路网"):
   node.layers=2
  for i in node.mesh.get_surface_count():
   surfaces+=1
   if check:triangles+=node.mesh.surface_get_arrays(i)[Mesh.ARRAY_INDEX].size()/3
   var mat=node.mesh.surface_get_material(i)
   if mat is StandardMaterial3D:
    mat.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    if mat.resource_name=="water":
     node.set_surface_override_material(i,lake)
     water_count+=1
    if mat.resource_name=="leaves":
     leaves_count+=1
     mat.backlight_enabled=true
     mat.backlight=Color(0.24,0.28,0.17)
     mat.alpha_scissor_threshold=0.287
     mat.roughness=.93
     mat.metallic_specular=.15
    if mat.resource_name!="water":
     var finish=finish_library.finish_material(mat,str(node.name))
     if finish!=mat:node.set_surface_override_material(i,finish)
 print("FINISHES library=",finish_library.cache.size()," solid=",finish_library.n_parts," glazed=",finish_library.n_panes)
 if baking:
  check=true
  bake_views()
  return
 add_child(lake_view)
 lake_view.setup(eye,grounds.water)
 print("MATERIALS water=",water_count," leaves=",leaves_count)
 print("CAMPUS_READY groups=",parts.size()," surfaces=",surfaces ," triangles=",triangles if check else "see --verify"," terrain=",grid.size()," landmarks=",places.size()," renderer=",RenderingServer.get_current_rendering_method())
 build_hud()
 jump(SPORTS+1)
 if OS.get_cmdline_user_args().has("--angles"):
  check=true
  angles()
  return
 if check:
  if parts.size()!=102 or triangles!=2578347 or grid.size()!=18042354 or places.size()!=125:
   get_tree().quit(2)
   return
  verify()
 else:
  set_looking(true)

func build_hud():
 var f=SystemFont.new()
 f.font_names=PackedStringArray(["Microsoft YaHei UI","Microsoft YaHei","Noto Sans CJK SC"])
 var panel=PanelContainer.new()
 var box=StyleBoxFlat.new()
 box.bg_color=Color(0.028,0.082,0.102,0.89)
 box.set_corner_radius_all(14)
 box.content_margin_left=17
 box.content_margin_right=17
 box.content_margin_top=10
 box.content_margin_bottom=10
 panel.add_theme_stylebox_override("panel",box)
 overlay.add_child(panel)
 panel.position=Vector2(24,20)
 var row=HBoxContainer.new()
 row.add_theme_constant_override("separation",22)
 panel.add_child(row)
 menu.add_theme_font_override("font",f)
 menu.get_popup().add_theme_font_override("font",f)
 menu.add_item("校园地标   ·   跳转")
 menu.add_separator("青教公寓与操场")
 for i in range(SPORTS,places.size()):menu.add_item(places[i][0],i+1)
 menu.add_separator("文博楼与一食堂")
 for i in range(ROOFS,SPORTS):menu.add_item(places[i][0],i+1)
 menu.add_separator("屋顶、地台与西南门")
 for i in range(SURVEY,ROOFS):menu.add_item(places[i][0],i+1)
 menu.add_separator("精修第四次")
 for i in range(FOURTH,SURVEY):menu.add_item(places[i][0],i+1)
 menu.add_separator("精修第三次")
 for i in range(THIRD,FOURTH):menu.add_item(places[i][0],i+1)
 menu.add_separator("精修 · 建筑衔接")
 for i in range(JOINTS,THIRD):menu.add_item(places[i][0],i+1)
 menu.add_separator("精修第一次")
 for i in range(FIRST_DETAIL,JOINTS):menu.add_item(places[i][0],i+1)
 menu.add_separator("校园地标")
 for i in FIRST_DETAIL:menu.add_item(places[i][0],i+1)
 menu.item_selected.connect(func(i):
  jump(menu.get_item_id(i))
  set_looking.call_deferred(true)
 )
 menu.focus_mode=Control.FOCUS_NONE
 row.add_child(menu)
 for ctl in [caption]:
  ctl.add_theme_font_override("font",f)
  ctl.add_theme_font_size_override("font_size",18)
  ctl.add_theme_color_override("font_color",Color("#ebfeca"))
  row.add_child(ctl)
 var hint=Label.new()
 overlay.add_child(hint)
 hint.add_theme_font_override("font",f)
 hint.add_theme_font_size_override("font_size",17)
 hint.add_theme_stylebox_override("normal",box)
 hint.text="WASD 移动    鼠标转向    Tab 光标    Q 降低    E 升高    Shift 加速    F 步行 / 航拍    1–9、0 机位    PgUp / PgDn 精修点    H 隐藏界面    F11 全屏"
 hint.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
 hint.position=Vector2(24,837)

func pose(x:float,y:float,z:float,h:float,a:float,fov:float,title:String):
 walking=false
 eye.position=Vector3(x-727,y,z-561)*S
 yaw=h
 pitch=a
 eye.fov=fov
 name_now=title
 eye.rotation=Vector3(pitch,-yaw,0)
 eye.near=clampf(eye.position.y*0.007,0.055,2.8)
 $Sun.directional_shadow_max_distance=clampf(245.+eye.position.y*1.7,245.,1360.)

func preset(i):
 var q=SHOTS[i]
 pose(q[0],q[1],q[2],q[3],q[4],q[5],q[6])
 menu.select(0)

func jump(index):
 if index<1:return
 var k=index-1
 if k>=FIRST_DETAIL:detail_index=k-FIRST_DETAIL
 if k==0:
  preset(8)
  return
 var q=places[k]
 if walking:
  land(q[3],q[4])
  yaw=deg_to_rad(q[5])
  pitch=q[12]
 else:
  pose(q[7],q[8],q[9],q[10],q[11],q[13] if q.size()>13 else (67 if k==FIRST_DETAIL else 54),q[0])
 name_now=q[0]
 menu.select(0)


func ground(x:float,z:float,upper:=false)->float:
 var i=roundi((x-305)*4)
 var j=roundi((z-230)*4)
 if i<0 or j<0 or i>=3421 or j>=2637:return -99.0
 if upper and absf(x-791)<22.2 and z>=587.8 and z<596:return 4.32
 return grid.decode_s16(2*(j*3421+i))*0.001

func land(x:float,z:float):
 x=clampf(x,308,1156)
 z=clampf(z,231,887)
 for i in range(0,95):
  for j in range(24):
   var u=x+i*sin(j*PI/12)
   var v=z+i*cos(j*PI/12)
   var y=ground(u,v)
   if y> -20:
    eye.position=Vector3((u-727)*S,y*S+1.65,(v-561)*S)
    walking=true
    eye.fov=68
    pitch=0.08
    return

func walk_step(offset:Vector3):
 var p=eye.position+offset
 var old=(eye.position.y-1.65)/S
 var y=ground(p.x/S+727,p.z/S+561,old>3.1)
 if absf(old-y)<0.46:
  p.y=y*S+1.65
  eye.position=p

func set_looking(enabled:bool):
 looking=enabled
 if not check:
  Input.mouse_mode=Input.MOUSE_MODE_CAPTURED if enabled and get_window().has_focus() else Input.MOUSE_MODE_VISIBLE

func _notification(what):
 if not is_node_ready() or check:return
 if what==NOTIFICATION_APPLICATION_FOCUS_OUT:
  Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
 elif what==NOTIFICATION_APPLICATION_FOCUS_IN:
  set_looking.call_deferred(looking)

func handle_look(event):
 if event is InputEventKey and event.keycode==KEY_TAB and event.pressed and not event.echo:
  set_looking(not looking)
  return true
 if event is InputEventMouseMotion and looking:
  yaw+=event.screen_relative.x*0.0033
  pitch=clampf(pitch-event.screen_relative.y*0.0033,-1.55,1.46)
  return true
 return false

func _input(event):
 if not check and handle_look(event):get_viewport().set_input_as_handled()

func _unhandled_input(event):
 if check:return
 if event is InputEventMouseButton:
  if event.pressed and event.button_index in [MOUSE_BUTTON_WHEEL_UP,MOUSE_BUTTON_WHEEL_DOWN]:
   eye.fov=clampf(eye.fov+(3 if event.button_index==MOUSE_BUTTON_WHEEL_DOWN else -3),24,84)
 if event is InputEventKey and event.pressed and not event.echo:
  var key=event.keycode
  if key>=KEY_0 and key<=KEY_9:preset((key-KEY_0+9)%10)
  if key in [KEY_PAGEUP,KEY_PAGEDOWN]:
   var next=posmod(detail_index+(1 if key==KEY_PAGEDOWN else -1),places.size()-FIRST_DETAIL)
   jump(FIRST_DETAIL+next+1)
  if key==KEY_H:overlay.visible=not overlay.visible
  if key==KEY_F11:DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED if DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_FULLSCREEN else DisplayServer.WINDOW_MODE_FULLSCREEN)
  if key==KEY_F:
   if walking:
    walking=false
    eye.position.y=maxf(8,eye.position.y+5)
    pitch=-0.19
    eye.fov=54
   else:land(eye.position.x/S+727,eye.position.z/S+561)
  if key==KEY_ESCAPE:get_tree().quit()

func down(k):return float(Input.is_key_pressed(k))

func _process(dt):
 if check:return
 var v=Vector3(down(KEY_D)-down(KEY_A),0,down(KEY_S)-down(KEY_W)).rotated(Vector3.UP,-yaw)
 if not walking:v.y=down(KEY_E)-down(KEY_Q)
 if v.length_squared()>0:name_now="自由漫游"
 var speed=1.76 if walking else clampf(eye.position.y*0.71,13,170)
 v=v.normalized()*speed*minf(dt,0.09)*(2.75 if Input.is_key_pressed(KEY_SHIFT) else 1.0)
 if walking:
  var n=maxi(1,ceili(v.length()/0.1))
  for i in n:
   walk_step(Vector3(v.x/n,0,0))
   walk_step(Vector3(0,0,v.z/n))
 else:
  eye.position+=v
  eye.position=eye.position.clamp(Vector3(-630,1.4,-460),Vector3(620,860,710))
 eye.rotation=Vector3(pitch,-yaw,0)
 eye.near=clampf(eye.position.y*0.007,0.055,2.8)
 $Sun.directional_shadow_max_distance=clampf(245.+eye.position.y*1.7,245.,1360.)
 show_reading()

func show_reading():
 var p=eye.position
 caption.text="%s   /   %s      X %.2f    Y %.2f    Z %.2f m      朝向 %.1f°    俯仰 %.1f°" % ["步行" if walking else "航拍",name_now,p.x,p.y,p.z,fposmod(rad_to_deg(yaw),360.0),rad_to_deg(pitch)]

func bake_views():
 overlay.visible=false
 var folder=OS.get_environment("CAMPUS_SHOTS")
 var f=FileAccess.open(folder.path_join("reflections.bin"),FileAccess.WRITE)
 f.store_buffer("CZR1".to_ascii_buffer())
 f.store_32(finish_library.spots.size())
 var id=0
 for q in finish_library.spots:
  var side=0
  for a in [[0.,0.],[PI*.5,0.],[PI,0.],[-PI*.5,0.],[0.,PI*.5],[0.,-PI*.5]]:
   pose(q[0],q[1],q[2],a[0],a[1],90.,"")
   for frame in (6 if id==0 and side==0 else 2):await RenderingServer.frame_post_draw
   var image=get_viewport().get_texture().get_image()
   if image.get_width()!=image.get_height():
    push_error("Capture requires a square viewport")
    get_tree().quit(11)
    return
   var data=image.save_jpg_to_buffer(.925)
   f.store_32(data.size())
   f.store_buffer(data)
   if side in [0,1,2,3] and id%2==0:image.save_jpg(folder.path_join("probe-%d-%d.jpg"%[id,side]),.86)
   side+=1
  id+=1
  if id%8==0: print("CAPTURE ",id)
 f.close()
 print("CAPTURE_DONE ",id)
 get_tree().quit()

func angles():
 overlay.visible=false
 var folder=OS.get_environment("CAMPUS_SHOTS")
 var views=JSON.parse_string(FileAccess.get_file_as_string(folder.path_join("angles.json")))
 for q in views:
  var code=q[0]
  pose(q[1],q[2],q[3],q[4],q[5],q[6],code)
  var frames=int(q[7]) if q.size()>7 else 6
  var start=Time.get_ticks_msec()
  for frame in frames:
   if frame==2:start=Time.get_ticks_msec()
   await RenderingServer.frame_post_draw
  var ms=(Time.get_ticks_msec()-start)/float(maxi(1,frames-2))
  var img=get_viewport().get_texture().get_image()
  img.save_jpg(folder.path_join("%s.jpg"%code),.975)
  if code.begins_with("diag"):
   print("reflected=",grounds.water.get_shader_parameter("reflected")," active=",lake_view.active," location=",lake_view.camera.global_position)
   lake_view.mirror.get_texture().get_image().save_jpg(folder.path_join(code+"-mirror.jpg"),.98)
  print("ANGLE ",code," time_ms=",snappedf(ms,0.1)," prims=",Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)," draw=",Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)," VRAM_MB=",round(Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)/1048576.))
 get_tree().quit()

func verify():
 var motion=InputEventMouseMotion.new()
 motion.screen_relative=Vector2(10,-5)
 var toggle=InputEventKey.new()
 toggle.pressed=true
 toggle.keycode=KEY_TAB
 var initial=Vector2(yaw,pitch)
 handle_look(motion)
 handle_look(toggle)
 handle_look(motion)
 handle_look(toggle)
 if not looking or not Vector2(yaw,pitch).is_equal_approx(initial+Vector2(.033,.0165)):
  get_tree().quit(7)
  return
 print("PASS mouse motion without buttons and Tab cursor mode")
 overlay.visible=false
 for i in range(FOURTH,places.size()):
  jump(i+1)
  for frame in 4:await RenderingServer.frame_post_draw
  var image=get_viewport().get_texture().get_image()
  var target=OS.get_environment("CAMPUS_SHOTS").path_join("fourth-%d.jpg"%i)
  if image.save_jpg(target,0.96)!=OK:
   get_tree().quit(5)
   return
  print("VIEW ",i," saved")
 for q in [[727+74.06/S,18.53/S,561+147.67/S,deg_to_rad(89.4),deg_to_rad(-15.6),45,"staff"],
  [846,1.65/S,725,PI/2,.14,60,"staff-door"],
  [578,1.84,747.25,-PI/2,0,66,"inside12"],[578,1.84,814.75,PI/2,0,66,"inside10"],[942,38,593,2.68,-.69,58,"eave"],[963,23,632,-.46,-.25,62,"rear"],[1098,5,803,PI/2,-.065,66,"boys"],
  [569,1.84,856,2.17,-.16,57,"iron"],[811,1.87,244,2.35,.066,62,"woods"],
  [594,2,843,2.07,.09,65,"white"],[650,2,871,.68,.11,62,"retail"],
  [460,3,732,-.55,-.155,58,"net"],[444,4.8,662,-.47,-.22,62,"courts"],
  [791,1.84,236,PI,0,68,"north"],[474,17,873,-.77,-.61,60,"corner"],[813,58,575,-2.65,-.47,53,"dome"],[522,55,362,-2.44,-.55,59,"ducts"],[449,2.16,858.78,1.39,.047,67,"entry"],[875,46,489,2.53,-1.1,55,"stage"]]:
  pose(q[0],q[1],q[2],q[3],q[4],q[5],q[6])
  for frame in 4:await RenderingServer.frame_post_draw
  var preview=get_viewport().get_texture().get_image()
  preview.save_jpg(OS.get_environment("CAMPUS_SHOTS").path_join("fourth-%s.jpg"%q[6]),0.96)
 for j in range(2,places.size()+1):
  walking=true
  jump(j)
  if ground(eye.position.x/S+727,eye.position.z/S+561)<=-20:
   get_tree().quit(4)
   return
  walking=false
  jump(j)
 print("VERIFIED ",places.size()-1," walk and flight destinations")
 overlay.visible=true
 jump(SPORTS+1)
 show_reading()
 for frame in 4:await RenderingServer.frame_post_draw
 get_viewport().get_texture().get_image().save_jpg(OS.get_environment("CAMPUS_SHOTS").path_join("fourth-hud.jpg"),0.96)
 for z in [747.25,814.75]:
  for dir in [-1,1]:
   land(594 if dir<0 else 566,z)
   var start=eye.position
   for step in 280:walk_step(Vector3(dir*.1*S,0,0))
   var travel=(eye.position.x-start.x)*dir/S
   print("PASSAGE ",z," direction=",dir," travel=",travel*S,"m")
   if absf(travel-28.)>.02:
    get_tree().quit(6)
    return
 for dir in [-1,1]:
  land(465 if dir<0 else 449,858.75)
  var start_x=eye.position.x
  for step in 160:walk_step(Vector3(dir*.1*S,0,0))
  if absf((eye.position.x-start_x)*dir/S-16.)>.025:
   get_tree().quit(8)
   return
 print("PASS east-facing gate in both directions")
 land(449,858.75)
 for step in 630:walk_step(Vector3(.1*S,0,0))
 for step in 135:walk_step(Vector3(0,0,-.1*S))
 if Vector2(eye.position.x/S+727,eye.position.z/S+561).distance_to(Vector2(512,845.25))>.05:
  get_tree().quit(9)
  return
 print("PASS walk from track gate to faculty residence south entrance")
 preset(3)
 land(791,745)
 var before=eye.position
 for j in 40:walk_step(Vector3(0,0,0.1))
 print("WALK_METERS ",before.distance_to(eye.position))
 get_tree().quit(0 if before.distance_to(eye.position)>3.9 else 3)
