// 通知系统
function showNotification(type, title, message, duration = 3000) {
  const container = document.getElementById('notificationContainer');
  
  // 创建通知元素
  const notification = document.createElement('div');
  notification.className = `notification ${type}`;
  
  // 根据类型选择图标
  let icon = '';
  switch(type) {
    case 'success':
      icon = '✓';
      break;
    case 'error':
      icon = '✕';
      break;
    case 'warning':
      icon = '⚠';
      break;
    case 'info':
      icon = 'ℹ';
      break;
    default:
      icon = 'ℹ';
  }
  
  notification.innerHTML = `
    <div class="notification-icon">${icon}</div>
    <div class="notification-content">
      <div class="notification-title">${title}</div>
      ${message ? `<div class="notification-message">${message}</div>` : ''}
    </div>
    <button class="notification-close" onclick="this.parentElement.remove()">×</button>
  `;
  
  // 添加到容器
  container.appendChild(notification);
  
  // 触发显示动画
  setTimeout(() => {
    notification.classList.add('show');
  }, 100);
  
  // 自动移除
  setTimeout(() => {
    if (notification.parentElement) {
      notification.classList.remove('show');
      setTimeout(() => {
        if (notification.parentElement) {
          notification.remove();
        }
      }, 400);
    }
  }, duration);
  
  return notification;
}

// 快捷方法
function showSuccess(title, message) {
  return showNotification('success', title, message);
}

function showError(title, message) {
  return showNotification('error', title, message);
}

function showWarning(title, message) {
  return showNotification('warning', title, message);
}

function showSuccessMessage(message) {
  showSuccess('操作成功', message);
}