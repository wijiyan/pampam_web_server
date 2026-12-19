<?php
// Pampam Web Server - Welcome Dashboard
$php_version = phpversion();
$server_software = $_SERVER['SERVER_SOFTWARE'] ?? 'Nginx';
$loaded_extensions = get_loaded_extensions();
sort($loaded_extensions);

// Test MySQL connection
$mysql_connected = false;
$mysql_error = null;
$mysql_version = 'Unknown';

try {
    $pdo = new PDO('mysql:host=127.0.0.1;port=3306', 'root', '', [
        PDO::ATTR_TIMEOUT => 2,
        PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION
    ]);
    $mysql_connected = true;
    $stmt = $pdo->query('SELECT VERSION() as ver');
    $row = $stmt->fetch();
    $mysql_version = $row['ver'] ?? 'Active';
} catch (Exception $e) {
    $mysql_error = $e->getMessage();
}

$important_exts = ['curl', 'gd', 'intl', 'mbstring', 'mysqli', 'openssl', 'pdo_mysql', 'pdo_sqlite', 'zip'];
?>
<!DOCTYPE html>
<html lang="id">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Pampam Web Server</title>
    <link rel="preconnect" href="https://fonts.googleapis.com">
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
    <link href="https://fonts.googleapis.com/css2?family=Plus+Jakarta+Sans:wght@300;400;500;600;700;800&family=JetBrains+Mono:wght@400;500&display=swap" rel="stylesheet">
    <style>
        :root {
            --bg: #090d16;
            --surface: #111827;
            --surface-hover: #1a2333;
            --surface-border: rgba(255, 255, 255, 0.08);
            --primary: #6366f1;
            --primary-glow: rgba(99, 102, 241, 0.25);
            --emerald: #10b981;
            --emerald-glow: rgba(16, 185, 129, 0.25);
            --rose: #f43f5e;
            --rose-glow: rgba(244, 63, 94, 0.25);
            --cyan: #06b6d4;
            --amber: #f59e0b;
            --text-main: #f8fafc;
            --text-muted: #94a3b8;
            --text-dim: #64748b;
        }

        * {
            box-sizing: border-box;
            margin: 0;
            padding: 0;
        }

        body {
            font-family: 'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, sans-serif;
            background-color: var(--bg);
            color: var(--text-main);
            min-height: 100vh;
            display: flex;
            flex-direction: column;
            background-image: 
                radial-gradient(ellipse at 20% 0%, rgba(99, 102, 241, 0.15) 0%, transparent 50%),
                radial-gradient(ellipse at 80% 10%, rgba(6, 182, 212, 0.12) 0%, transparent 45%);
            background-attachment: fixed;
        }

        header {
            padding: 2.5rem 2rem 1.5rem;
            max-width: 1200px;
            width: 100%;
            margin: 0 auto;
            display: flex;
            align-items: center;
            justify-content: space-between;
            border-bottom: 1px solid var(--surface-border);
        }

        .brand {
            display: flex;
            align-items: center;
            gap: 1rem;
        }

        .brand-icon {
            width: 48px;
            height: 48px;
            background: linear-gradient(135deg, #6366f1, #06b6d4);
            border-radius: 14px;
            display: flex;
            align-items: center;
            justify-content: center;
            box-shadow: 0 8px 24px var(--primary-glow);
        }

        .brand-icon svg {
            width: 26px;
            height: 26px;
            fill: none;
            stroke: white;
            stroke-width: 2.2;
            stroke-linecap: round;
            stroke-linejoin: round;
        }

        .brand h1 {
            font-size: 1.6rem;
            font-weight: 800;
            letter-spacing: -0.5px;
            background: linear-gradient(135deg, #ffffff, #cbd5e1);
            -webkit-background-clip: text;
            -webkit-text-fill-color: transparent;
        }

        .brand p {
            font-size: 0.85rem;
            color: var(--text-muted);
            margin-top: 2px;
        }

        .badge-live {
            display: inline-flex;
            align-items: center;
            gap: 0.5rem;
            padding: 0.4rem 0.9rem;
            background: rgba(16, 185, 129, 0.12);
            border: 1px solid rgba(16, 185, 129, 0.3);
            border-radius: 9999px;
            font-size: 0.82rem;
            font-weight: 600;
            color: #34d399;
        }

        .badge-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            background: #10b981;
            box-shadow: 0 0 8px #10b981;
            animation: pulse 2s infinite;
        }

        @keyframes pulse {
            0%, 100% { opacity: 1; transform: scale(1); }
            50% { opacity: 0.4; transform: scale(0.9); }
        }

        main {
            max-width: 1200px;
            width: 100%;
            margin: 0 auto;
            padding: 2.5rem 2rem;
            flex: 1;
            display: flex;
            flex-direction: column;
            gap: 2rem;
        }

        .grid-cards {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
            gap: 1.5rem;
        }

        .card {
            background: var(--surface);
            border: 1px solid var(--surface-border);
            border-radius: 18px;
            padding: 1.6rem;
            display: flex;
            flex-direction: column;
            gap: 1.2rem;
            position: relative;
            overflow: hidden;
            transition: transform 0.2s, border-color 0.2s, box-shadow 0.2s;
        }

        .card:hover {
            transform: translateY(-2px);
            border-color: rgba(99, 102, 241, 0.35);
            box-shadow: 0 12px 30px rgba(0, 0, 0, 0.35);
        }

        .card-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
        }

        .card-title {
            display: flex;
            align-items: center;
            gap: 0.75rem;
        }

        .card-title h2 {
            font-size: 1.15rem;
            font-weight: 700;
        }

        .card-title .icon-wrap {
            width: 36px;
            height: 36px;
            border-radius: 10px;
            display: flex;
            align-items: center;
            justify-content: center;
        }

        .icon-nginx { background: rgba(16, 185, 129, 0.15); color: #34d399; }
        .icon-php { background: rgba(99, 102, 241, 0.15); color: #818cf8; }
        .icon-mysql { background: rgba(6, 182, 212, 0.15); color: #22d3ee; }

        .status-pill {
            font-size: 0.75rem;
            font-weight: 700;
            padding: 0.25rem 0.65rem;
            border-radius: 9999px;
            letter-spacing: 0.5px;
            text-transform: uppercase;
        }

        .status-ok {
            background: rgba(16, 185, 129, 0.15);
            color: #34d399;
            border: 1px solid rgba(16, 185, 129, 0.25);
        }

        .status-warn {
            background: rgba(244, 63, 94, 0.15);
            color: #fb7185;
            border: 1px solid rgba(244, 63, 94, 0.25);
        }

        .metrics-list {
            display: flex;
            flex-direction: column;
            gap: 0.6rem;
            background: rgba(0, 0, 0, 0.25);
            padding: 0.9rem 1rem;
            border-radius: 12px;
            border: 1px solid rgba(255, 255, 255, 0.04);
        }

        .metric-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            font-size: 0.85rem;
        }

        .metric-label {
            color: var(--text-muted);
        }

        .metric-value {
            font-family: 'JetBrains Mono', monospace;
            font-weight: 500;
            color: #e2e8f0;
        }

        .btn-link {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 0.5rem;
            padding: 0.75rem 1.2rem;
            border-radius: 12px;
            text-decoration: none;
            font-weight: 600;
            font-size: 0.88rem;
            transition: all 0.2s;
            cursor: pointer;
            border: 1px solid transparent;
        }

        .btn-primary {
            background: linear-gradient(135deg, #6366f1, #4f46e5);
            color: white;
            box-shadow: 0 4px 14px var(--primary-glow);
        }

        .btn-primary:hover {
            background: linear-gradient(135deg, #4f46e5, #4338ca);
            transform: translateY(-1px);
        }

        .btn-secondary {
            background: rgba(255, 255, 255, 0.05);
            color: var(--text-main);
            border: 1px solid var(--surface-border);
        }

        .btn-secondary:hover {
            background: rgba(255, 255, 255, 0.1);
            color: white;
        }

        .panel-section {
            background: var(--surface);
            border: 1px solid var(--surface-border);
            border-radius: 18px;
            padding: 1.8rem;
            display: flex;
            flex-direction: column;
            gap: 1.2rem;
        }

        .panel-title {
            font-size: 1.1rem;
            font-weight: 700;
            display: flex;
            align-items: center;
            justify-content: space-between;
        }

        .ext-tags {
            display: flex;
            flex-wrap: wrap;
            gap: 0.5rem;
        }

        .tag {
            font-size: 0.78rem;
            font-family: 'JetBrains Mono', monospace;
            padding: 0.35rem 0.65rem;
            border-radius: 8px;
            background: rgba(255, 255, 255, 0.04);
            border: 1px solid var(--surface-border);
            color: #cbd5e1;
            display: inline-flex;
            align-items: center;
            gap: 0.4rem;
        }

        .tag.tag-active {
            background: rgba(16, 185, 129, 0.08);
            border-color: rgba(16, 185, 129, 0.25);
            color: #34d399;
        }

        .quick-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 1rem;
        }

        footer {
            margin-top: auto;
            text-align: center;
            padding: 2rem;
            border-top: 1px solid var(--surface-border);
            font-size: 0.85rem;
            color: var(--text-dim);
        }

        footer strong {
            color: var(--text-muted);
        }
    </style>
</head>
<body>

<header>
    <div class="brand">
        <div class="brand-icon">
            <svg viewBox="0 0 24 24">
                <rect x="2" y="2" width="20" height="8" rx="2" ry="2"></rect>
                <rect x="2" y="14" width="20" height="8" rx="2" ry="2"></rect>
                <line x1="6" y1="6" x2="6.01" y2="6"></line>
                <line x1="6" y1="18" x2="6.01" y2="18"></line>
            </svg>
        </div>
        <div>
            <h1>Pampam Server</h1>
            <p>Self-Hosted Web Development Environment</p>
        </div>
    </div>
    <div class="badge-live">
        <span class="badge-dot"></span>
        <span>All Systems Running</span>
    </div>
</header>

<main>
    <div class="grid-cards">
        <!-- Nginx Card -->
        <div class="card">
            <div class="card-header">
                <div class="card-title">
                    <div class="icon-wrap icon-nginx">
                        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <circle cx="12" cy="12" r="10"></circle>
                            <line x1="2" y1="12" x2="22" y2="12"></line>
                            <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"></path>
                        </svg>
                    </div>
                    <h2>Nginx</h2>
                </div>
                <span class="status-pill status-ok">Active</span>
            </div>
            <div class="metrics-list">
                <div class="metric-row">
                    <span class="metric-label">Software</span>
                    <span class="metric-value"><?php echo htmlspecialchars($server_software); ?></span>
                </div>
                <div class="metric-row">
                    <span class="metric-label">Port</span>
                    <span class="metric-value">80 (HTTP)</span>
                </div>
                <div class="metric-row">
                    <span class="metric-label">Doc Root</span>
                    <span class="metric-value"><?php echo htmlspecialchars($_SERVER['DOCUMENT_ROOT'] ?? 'html'); ?></span>
                </div>
            </div>
            <div style="margin-top: auto; display: flex; gap: 0.75rem;">
                <a href="/" class="btn-link btn-secondary" style="flex: 1;">Refresh</a>
            </div>
        </div>

        <!-- PHP Card -->
        <div class="card">
            <div class="card-header">
                <div class="card-title">
                    <div class="icon-wrap icon-php">
                        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <polygon points="12 2 2 7 12 12 22 7 12 2"></polygon>
                            <polyline points="2 17 12 22 22 17"></polyline>
                            <polyline points="2 12 12 17 22 12"></polyline>
                        </svg>
                    </div>
                    <h2>PHP FastCGI</h2>
                </div>
                <span class="status-pill status-ok">v<?php echo $php_version; ?></span>
            </div>
            <div class="metrics-list">
                <div class="metric-row">
                    <span class="metric-label">Interface</span>
                    <span class="metric-value"><?php echo php_sapi_name(); ?> (127.0.0.1:9000)</span>
                </div>
                <div class="metric-row">
                    <span class="metric-label">Memory Limit</span>
                    <span class="metric-value"><?php echo ini_get('memory_limit'); ?></span>
                </div>
                <div class="metric-row">
                    <span class="metric-label">Max Upload</span>
                    <span class="metric-value"><?php echo ini_get('upload_max_filesize'); ?></span>
                </div>
            </div>
            <div style="margin-top: auto; display: flex; gap: 0.75rem;">
                <a href="/phpinfo.php" class="btn-link btn-primary" style="flex: 1;">View phpinfo()</a>
            </div>
        </div>

        <!-- MySQL Card -->
        <div class="card">
            <div class="card-header">
                <div class="card-title">
                    <div class="icon-wrap icon-mysql">
                        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                            <ellipse cx="12" cy="5" rx="9" ry="3"></ellipse>
                            <path d="M21 12c0 1.66-4 3-9 3s-9-1.34-9-3"></path>
                            <path d="M3 5v14c0 1.66 4 3 9 3s9-1.34 9-3V5"></path>
                        </svg>
                    </div>
                    <h2>MySQL</h2>
                </div>
                <?php if ($mysql_connected): ?>
                    <span class="status-pill status-ok">Connected</span>
                <?php else: ?>
                    <span class="status-pill status-warn">Offline</span>
                <?php endif; ?>
            </div>
            <div class="metrics-list">
                <div class="metric-row">
                    <span class="metric-label">Port / Host</span>
                    <span class="metric-value">127.0.0.1:3306</span>
                </div>
                <div class="metric-row">
                    <span class="metric-label">User / Pass</span>
                    <span class="metric-value">root / (empty)</span>
                </div>
                <div class="metric-row">
                    <span class="metric-label">Version</span>
                    <span class="metric-value"><?php echo htmlspecialchars($mysql_version); ?></span>
                </div>
            </div>
            <div style="margin-top: auto; display: flex; gap: 0.75rem;">
                <a href="/adminer.php" class="btn-link btn-primary" style="flex: 1;">Database Manager (Adminer)</a>
            </div>
        </div>
    </div>

    <!-- Quick Tools Section -->
    <div class="panel-section">
        <div class="panel-title">
            <span>Quick Management Tools</span>
            <span style="font-size: 0.8rem; color: var(--text-muted); font-weight: 500;">Pampam Server Suite</span>
        </div>
        <div class="quick-actions">
            <a href="/adminer.php" class="btn-link btn-primary">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                    <ellipse cx="12" cy="5" rx="9" ry="3"></ellipse>
                    <path d="M21 12c0 1.66-4 3-9 3s-9-1.34-9-3"></path>
                    <path d="M3 5v14c0 1.66 4 3 9 3s9-1.34 9-3V5"></path>
                </svg>
                Launch Adminer (phpMyAdmin Alternative)
            </a>
            <a href="/phpinfo.php" class="btn-link btn-secondary">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                    <circle cx="12" cy="12" r="10"></circle>
                    <line x1="12" y1="16" x2="12" y2="12"></line>
                    <line x1="12" y1="8" x2="12.01" y2="8"></line>
                </svg>
                Full PHP Configuration
            </a>
        </div>
    </div>

    <!-- Loaded Extensions Section -->
    <div class="panel-section">
        <div class="panel-title">
            <span>Essential PHP Extensions</span>
            <span style="font-size: 0.8rem; color: #34d399; font-weight: 600;">
                <?php echo count($loaded_extensions); ?> Extensions Loaded
            </span>
        </div>
        <div class="ext-tags">
            <?php foreach ($important_exts as $ext): 
                $active = extension_loaded($ext);
            ?>
                <span class="tag <?php echo $active ? 'tag-active' : ''; ?>">
                    <?php if ($active): ?>✓<?php else: ?>✗<?php endif; ?>
                    <?php echo $ext; ?>
                </span>
            <?php endforeach; ?>
        </div>
    </div>
</main>

<footer>
    <p>Powered by <strong>Pampam Server</strong> &bull; Nginx + PHP 8.5 + MySQL 26 &bull; Custom XAMPP Environment</p>
</footer>

</body>
</html>
