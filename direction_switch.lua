-- AegiKit · Aegisub 自动加载脚本
-- 读取 AegiKit.ini：
--    hide_direction=1  -> 隐藏编辑栏的两个文本方向按钮
--    toolbar=1         -> 显示 ASSDraw3 悬浮窗
-- 任一功能开启时静默启动助手（CreateProcess + CREATE_NO_WINDOW，不弹窗口、不阻塞启动）。
-- 便携版与安装版都适用（程序目录用 aegisub.decode_path("?data") 取得）。
-- 删除本文件即完全恢复原状。
script_name = "AegiKit"
script_description = "按 AegiKit.ini 启动小工具（隐藏方向按钮 / ASSDraw3 悬浮窗）"
script_author = "local"
script_version = "1.7"

local ok, err = pcall(function()
    local ffi = require("ffi")
    ffi.cdef[[
        unsigned long GetCurrentProcessId(void);
        int CloseHandle(void *h);
        typedef struct {
            uint32_t cb;
            const char *lpReserved;
            const char *lpDesktop;
            const char *lpTitle;
            uint32_t dwX, dwY, dwXSize, dwYSize;
            uint32_t dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            uint16_t wShowWindow;
            uint16_t cbReserved2;
            const char *lpReserved2;
            void *hStdInput;
            void *hStdOutput;
            void *hStdError;
        } STARTUPINFOA;
        typedef struct {
            void *hProcess;
            void *hThread;
            uint32_t dwProcessId;
            uint32_t dwThreadId;
        } PROCESS_INFORMATION;
        int CreateProcessA(const char *app, const char *cmd, void *pa, void *ta,
                           int inherit, uint32_t flags, void *env, const char *dir,
                           STARTUPINFOA *si, PROCESS_INFORMATION *pi);
    ]]

    local function dir_of(p) return (p:gsub("[/\\][^/\\]*$", "")) end

    local function token_dir(tok)
        local okd, p = pcall(function() return aegisub.decode_path(tok) end)
        if okd and type(p) == "string" and #p > 0 then return (p:gsub("[/\\]+$", "")) end
        return nil
    end

    local function exists(path)
        local f = io.open(path, "r")
        if f then f:close() return true end
        return false
    end

    local cand = {}
    local d1 = token_dir("?data")
    local d2 = token_dir("?user")
    if d1 then table.insert(cand, d1) end
    if d2 and d2 ~= d1 then table.insert(cand, d2) end

    local src = debug.getinfo(1, "S").source:gsub("^@", "")
    table.insert(cand, dir_of(dir_of(dir_of(src))))

    local ini_names = { "AegiKit.ini" }
    local exe_names = { "AegiKit.exe" }

    local app_dir, ini
    for _, d in ipairs(cand) do
        for _, n in ipairs(ini_names) do
            local probe = d .. "/" .. n
            if exists(probe) then
                app_dir = d
                ini = probe
                break
            end
        end
        if ini then break end
    end
    if not ini then return end

    local f = io.open(ini, "r")
    if not f then return end
    local content = f:read("*a") or ""
    f:close()

    local wantHide = content:match("hide_direction%s*=%s*1") or content:match("hidden%s*=%s*1")
    local wantToolbar = content:match("toolbar%s*=%s*1")
    if not wantHide and not wantToolbar then return end

    local exe
    for _, n in ipairs(exe_names) do
        local p = app_dir .. "/" .. n
        if exists(p) then exe = p break end
    end
    if not exe then return end

    local exe_win = exe:gsub("/", "\\")
    local pid = ffi.C.GetCurrentProcessId()
    local args = string.format('--sync --wait --watch --toolbar --pid %d', pid)

    local si = ffi.new("STARTUPINFOA")
    si.cb = ffi.sizeof(si)
    si.dwFlags = 0x1        -- STARTF_USESHOWWINDOW
    si.wShowWindow = 0      -- SW_HIDE

    local pi = ffi.new("PROCESS_INFORMATION")
    local cmdline = ffi.new("char[?]", #exe_win + #args + 4)
    ffi.copy(cmdline, string.format('"%s" %s', exe_win, args))

    local CREATE_NO_WINDOW = 0x08000000
    local okc = ffi.C.CreateProcessA(nil, cmdline, nil, nil, 0, CREATE_NO_WINDOW, nil, nil, si, pi)

    if okc ~= 0 then
        ffi.C.CloseHandle(pi.hThread)
        ffi.C.CloseHandle(pi.hProcess)
    end
end)
